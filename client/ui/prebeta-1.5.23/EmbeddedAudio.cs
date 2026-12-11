using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;

namespace AnotherClient.Discord {
 internal static class EmbeddedAudio {
  // Local obfuscation and authenticated integrity, not a claim of unextractable DRM.
  static readonly byte[] encryptionKey=Convert.FromBase64String("ENCRYPTION_KEY");
  static readonly byte[] authenticationKey=Convert.FromBase64String("AUTHENTICATION_KEY");
  internal static byte[] ReadResource(string name) {
   using(var input=typeof(EmbeddedAudio).Assembly.GetManifestResourceStream(name))
   using(var output=new MemoryStream()) {
    if(input==null)throw new InvalidDataException("Missing embedded audio");
    input.CopyTo(output);return Open(output.ToArray());
   }
  }
  internal static byte[] Open(byte[] sealedData) {
   if(sealedData==null||sealedData.Length<68||sealedData.Length>16*1024*1024
    ||Encoding.ASCII.GetString(sealedData,0,4)!="ACM2"||(sealedData.Length-52)%16!=0)
    throw new InvalidDataException("Invalid embedded audio");
   int signedLength=sealedData.Length-32;
   byte[] tag;
   using(var mac=new HMACSHA256(authenticationKey))tag=mac.ComputeHash(sealedData,0,signedLength);
   int mismatch=0;for(int i=0;i<32;i++)mismatch|=tag[i]^sealedData[signedLength+i];
   if(mismatch!=0)throw new CryptographicException("Embedded audio integrity failed");
   using(var aes=Aes.Create()) {
    aes.Key=encryptionKey;aes.Mode=CipherMode.CBC;aes.Padding=PaddingMode.PKCS7;
    var iv=new byte[16];Buffer.BlockCopy(sealedData,4,iv,0,16);aes.IV=iv;
    using(var decrypt=aes.CreateDecryptor()) {
     byte[] packed=decrypt.TransformFinalBlock(sealedData,20,signedLength-20);
     using(var input=new MemoryStream(packed))using(var deflate=new System.IO.Compression.DeflateStream(input,System.IO.Compression.CompressionMode.Decompress))using(var output=new MemoryStream()) {
      var buffer=new byte[65536];int read;while((read=deflate.Read(buffer,0,buffer.Length))>0){if(output.Length+read>12*1024*1024)throw new InvalidDataException("Audio exceeds limit");output.Write(buffer,0,read);}return output.ToArray();
     }
    }
   }
  }
 }

}
