using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace AnotherClient.Player
{
    public static class OwnedProfileMigration
    {
        public static string Partition(string origin)
        {
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes("AcPlayer.Profile.v1\n"+origin))).Replace("-","").ToLowerInvariant().Substring(0,24);
        }
        private static void NoLinks(string path)
        {
            string current=Path.GetFullPath(path);
            while(!String.IsNullOrEmpty(current)){
                if((Directory.Exists(current)||File.Exists(current))&&(File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)throw new IOException("Profile directory links are not supported.");
                current=Path.GetDirectoryName(current);
            }
        }
        public static bool TryMigrate(string root,string origin)
        {
            // This is the one verified public 1.5.19 -> Prebeta 1.5.20 move.
            // Never import a browser, Roblox profile or an arbitrary service.
            if(origin!="https://185.249.196.117")return false;
            string previous="https://163.245.199.221";
            string oldFolder=Path.Combine(Path.GetFullPath(root),Partition(previous));
            string newFolder=Path.Combine(Path.GetFullPath(root),Partition(origin));
            string oldFile=Path.Combine(oldFolder,"profile.bin"),newFile=Path.Combine(newFolder,"profile.bin");
            string temporary=null;byte[] plain=null,encoded=null;
            try{
                if(File.Exists(newFile)||!File.Exists(oldFile)||!Directory.Exists(newFolder))return false;
                NoLinks(oldFile);NoLinks(newFile);
                NoLinks(Path.Combine(oldFolder,"profile.lease"));
                if(new FileInfo(oldFile).Length>1048576)return false;
                using(var lease=new FileStream(Path.Combine(oldFolder,"profile.lease"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
                    plain=ProtectedData.Unprotect(File.ReadAllBytes(oldFile),Encoding.UTF8.GetBytes("AcPlayer.Profile.v1\n"+previous),DataProtectionScope.CurrentUser);
                    var json=new JavaScriptSerializer();json.MaxJsonLength=1048576;
                    var value=json.Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(plain));
                    object schema,owner;
                    if(value==null||!value.TryGetValue("schemaVersion",out schema)||!(schema is int)||(int)schema!=1||!value.TryGetValue("origin",out owner)||!String.Equals(owner as string,previous,StringComparison.Ordinal))return false;
                    if(!value.ContainsKey("cookies")||!value.ContainsKey("expires")||!value.ContainsKey("storage"))return false;
                    value["origin"]=origin;
                    encoded=Encoding.UTF8.GetBytes(json.Serialize(value));
                    byte[] encrypted=ProtectedData.Protect(encoded,Encoding.UTF8.GetBytes("AcPlayer.Profile.v1\n"+origin),DataProtectionScope.CurrentUser);
                    temporary=Path.Combine(newFolder,".migration-"+Guid.NewGuid().ToString("N")+".tmp");
                    using(var output=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)){output.Write(encrypted,0,encrypted.Length);output.Flush(true);}
                    NoLinks(newFile);File.Move(temporary,newFile);temporary=null;
                    // The normal profile loader validates every cookie/storage entry,
                    // and the normal authentication flow validates the session online.
                    return true;
                }
            }catch(IOException){return false;}
             catch(UnauthorizedAccessException){return false;}
             catch(CryptographicException){return false;}
             catch(ArgumentException){return false;}
             catch(FormatException){return false;}
             catch(InvalidOperationException){return false;}
            finally{
                if(plain!=null)Array.Clear(plain,0,plain.Length);
                if(encoded!=null)Array.Clear(encoded,0,encoded.Length);
                if(temporary!=null){try{if(File.Exists(temporary))File.Delete(temporary);}catch(IOException){}catch(UnauthorizedAccessException){}}
            }
        }
    }
}
