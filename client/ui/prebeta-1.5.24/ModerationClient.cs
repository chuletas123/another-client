using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("ModerationTransportTests")]

namespace AnotherClient.Moderation {
 // Compatibility entry points used by the existing launcher. No Window,
 // dispatcher, desktop input hook, or separate process is created.
 public static class ModerationClient {
  static readonly object Gate=new object(); static Session active;
  public static void BindNativeChild(Process child,object identity) {
   lock(Gate){if(active!=null)active.Dispose();active=null;try{active=new Session(child,identity);}catch(Exception e){Session.Log("BIND_"+e.GetType().Name);}}
  }
  public static void Close(){lock(Gate){if(active!=null)active.Dispose();active=null;}}
  static Session Get(int pid){lock(Gate){return active!=null&&active.Pid==pid?active:null;}}
  public static Task<Dictionary<string,object>> Handle(int pid,Dictionary<string,object> command) {
   var s=Get(pid);return s==null?Task.FromResult(new Dictionary<string,object>{{"ok",false},{"available",false}}):s.Handle(command);
  }
  public static async Task<bool> Allow(int pid,string path,string method) {
   if(ControlPath(path,method))return true;
   var s=Get(pid);if(s==null)return !Session.JoinPath(path)&&method=="GET";
   return await s.Allow(path,method).ConfigureAwait(false);
  }
  public static bool ControlPath(string p,string method) {
   // Exact control/identity paths only; never exempt a whole avatar/game service.
   if(p=="/services/apis/another-client/client-moderation")return true;
   if(p=="/services/apis/another-client/client-menu-music"||p=="/services/apis/another-client/client-ui-audio"||p=="/services/apis/another-client/client-game-state")return true;
   if(method=="POST"&&(p=="/services/apis/browser-tracker-api/device/initialize"||p=="/services/apis/discovery-api/omni-recommendation"||p=="/services/ecsv2/client/pbe"||p=="/services/ecsv2/timespent/pbe"||p=="/services/ephemeralcounters.api/v1.0/SequenceStatistics/BatchAddToSequencesV2"||p=="/services/ephemeralcounters.api/v1.1/Counters/BatchIncrement"))return true;
   if(p=="/services/www/another-client/ac-player/storage")return true;
   if(p=="/services/www/another-client/moderation/status"&&method=="GET")return true;
   if(p=="/services/www/another-client/moderation/acknowledge"&&method=="POST")return true;
   if(p=="/services/auth/v2/logout"||p=="/services/auth/v1/logout")return true;
   if(p=="/services/auth/v2/login"||p=="/services/auth/v2/signup"||p=="/services/auth/v1/login")return true;
   if(method=="GET"&&(p=="/services/users/v1/users/authenticated"||p=="/services/users/v1/users/authenticated/app-launch-info"))return true;
   if(method=="GET"){
    foreach(string resource in new[]{"assetdelivery","clientsettings","clientsettingscdn","locale","translations","gameinternationalization","thumbnails","thumbnailsdelivery","static","universal-app-configuration"})if(p.StartsWith("/services/"+resource+"/",StringComparison.Ordinal))return true;
    foreach(string asset in new[]{"/services/www/asset","/services/www/asset/","/services/assetgame/asset","/services/assetgame/asset/","/services/assetgame/thumbs/asset.ashx"})if(p==asset)return true;
    if(p.StartsWith("/services/apis/universal-app-configuration/",StringComparison.Ordinal)||p.StartsWith("/services/apis/guac-v2/",StringComparison.Ordinal))return true;
   }
   // Bundled CoreGui content needs no authenticated user action.
   return false;
  }
 }
 internal sealed class Session:IDisposable {
  readonly object identity; readonly Process child; readonly MethodInfo header,clear;
  readonly string origin; readonly HttpClient http; readonly SemaphoreSlim serial=new SemaphoreSlim(1,1);
  readonly CancellationTokenSource stop=new CancellationTokenSource(); readonly Stopwatch clock=Stopwatch.StartNew();
  string owner; Dictionary<string,object> snapshot; double checkedAt=-100; bool disposed;
  readonly bool diagnostics;string lastFailure;bool restrictionSeen;
  static bool Flag(Dictionary<string,object> doc,string key,bool flag){object value;return doc.TryGetValue(key,out value)&&value is bool&&(bool)value==flag;}
  internal static bool JoinPath(string path){return path.IndexOf("join",StringComparison.OrdinalIgnoreCase)>=0||path.IndexOf("launch",StringComparison.OrdinalIgnoreCase)>=0;}
  internal static void Log(string code){try{string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Another Client","Logs");Directory.CreateDirectory(dir);File.AppendAllText(Path.Combine(dir,"moderation-status.log"),DateTime.UtcNow.ToString("o")+" "+code+Environment.NewLine);}catch{}}
  void Failure(string code){if(lastFailure==code)return;lastFailure=code;if(diagnostics)Log(code);}
  internal int Pid{get{return child.Id;}}
  internal Session(Process process,object profile):this(process,profile,null){}
  internal Session(Process process,object profile,HttpMessageHandler transport) {
   if(process==null||profile==null)throw new ArgumentNullException();child=process;identity=profile;
   diagnostics=transport==null;
   var t=profile.GetType();header=t.GetMethod("SessionHeader",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
   clear=t.GetMethod("ClearSession",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
   origin=Convert.ToString(t.GetField("origin",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(profile));
   var uri=new Uri(origin);if(uri.Scheme!="https"||!uri.IsDefaultPort||uri.UserInfo.Length!=0||uri.AbsolutePath!="/")throw new InvalidOperationException();
   http=new HttpClient(transport??new HttpClientHandler{UseCookies=false,UseProxy=false,UseDefaultCredentials=false,AllowAutoRedirect=false,AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate}){Timeout=TimeSpan.FromSeconds(8)};
  }
  string Cookie(){return Convert.ToString(header.Invoke(identity,null));}
  static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=16};}
  static Dictionary<string,object> Result(bool ok,bool available){return new Dictionary<string,object>{{"ok",ok},{"available",available}};}
  async Task<Dictionary<string,object>> Read(HttpResponseMessage res){
   if(res.Content==null||res.Content.Headers.ContentLength>65536)throw new InvalidOperationException();
   await res.Content.LoadIntoBufferAsync(65536).ConfigureAwait(false);
   var value=Json().DeserializeObject(await res.Content.ReadAsStringAsync().ConfigureAwait(false))as Dictionary<string,object>;
   if(value==null)throw new InvalidOperationException();return value;
  }
  async Task<Dictionary<string,object>> Fetch(string cookie) {
   using(var req=new HttpRequestMessage(HttpMethod.Get,origin+"/services/www/another-client/moderation/status")) {
    req.Headers.TryAddWithoutValidation("Cookie",cookie);req.Headers.TryAddWithoutValidation("Accept","application/json");
    using(var res=await http.SendAsync(req,stop.Token).ConfigureAwait(false)){
     if(cookie!=Cookie())throw new InvalidOperationException();
     // An expired/revoked session must not unlock an authenticated page.
     if(!res.IsSuccessStatusCode){Failure("STATUS_HTTP_"+(int)res.StatusCode);res.EnsureSuccessStatusCode();}
     var doc=await Read(res).ConfigureAwait(false);object moderation;
     // Existing VPS returns just these two explicit false flags for a clear
     // account. Absence of moderation alone must never mean permission.
     if(Flag(doc,"notApproved",true)||Flag(doc,"isBanned",true))restrictionSeen=true;
     if(!doc.ContainsKey("moderation")&&Flag(doc,"notApproved",false)&&Flag(doc,"isBanned",false))doc["moderation"]=null;
     if(!doc.TryGetValue("moderation",out moderation)||(moderation!=null&&!(moderation is Dictionary<string,object>))){Failure("STATUS_SCHEMA_FIELDS_"+String.Join(",",new List<string>(doc.Keys).ConvertAll(k=>System.Text.RegularExpressions.Regex.IsMatch(k,"^[A-Za-z_]{1,40}$")?k:"field")));throw new InvalidOperationException();}
     if(moderation==null&&(Flag(doc,"notApproved",true)||Flag(doc,"isBanned",true))){Failure("STATUS_RESTRICTED_DETAILS_PENDING");throw new InvalidOperationException();}
     if(!doc.ContainsKey("serverNow")&&res.Headers.Date.HasValue)doc["serverNow"]=res.Headers.Date.Value.ToUnixTimeMillisecondsCompat();
     if(moderation!=null){var n=(Dictionary<string,object>)moderation;object id,kind;
      if(!n.TryGetValue("id",out id)||Convert.ToInt64(id)<=0||!n.TryGetValue("kind",out kind)||!(kind as string=="warning"||kind as string=="suspended"||kind as string=="permanent"))throw new InvalidOperationException();
      if(kind as string=="permanent")n["canReactivate"]=false;
     }
     snapshot=doc;owner=cookie;checkedAt=clock.Elapsed.TotalSeconds;restrictionSeen=moderation!=null;Failure(moderation==null?"STATUS_CLEAR":"STATUS_RESTRICTED");return doc;
    }
   }
  }
  async Task<Dictionary<string,object>> Status(string cookie,bool force) {
   if(!force&&owner==cookie&&snapshot!=null&&clock.Elapsed.TotalSeconds-checkedAt<2)return snapshot;
   return await Fetch(cookie).ConfigureAwait(false);
  }
  internal async Task<bool> Allow(string path,string method="GET") {
   if(disposed)return false;var cookie=Cookie();if(String.IsNullOrEmpty(cookie))return true;
   await serial.WaitAsync(stop.Token).ConfigureAwait(false);
   try{var doc=await Status(cookie,JoinPath(path)).ConfigureAwait(false);return !restrictionSeen&&doc["moderation"]==null;}
   catch(Exception ex){if(lastFailure==null)Failure("STATUS_ERROR_"+ex.GetType().Name);return !restrictionSeen&&!JoinPath(path)&&method=="GET"&&(snapshot==null||!snapshot.ContainsKey("moderation")||snapshot["moderation"]==null);}finally{serial.Release();}
  }
  internal async Task<Dictionary<string,object>> Handle(Dictionary<string,object> payload) {
   object op;if(payload==null||!payload.TryGetValue("action",out op)||payload.Count>3)return Result(false,false);
   string action=op as string;if(action!="status"&&action!="acknowledge"&&action!="logout")return Result(false,false);
   if(disposed)return Result(false,false);await serial.WaitAsync(stop.Token).ConfigureAwait(false);
   try {
    string cookie=Cookie();if(String.IsNullOrEmpty(cookie))return new Dictionary<string,object>{{"ok",true},{"available",true},{"authenticated",false}};
    if(action=="logout"){
     // Explicit user action. Revoke remotely and clear only the matching local session.
     try{await Post(cookie,"/services/auth/v2/logout",new Dictionary<string,object>()).ConfigureAwait(false);}catch{}finally{if(cookie==Cookie()&&clear!=null)clear.Invoke(identity,new object[]{cookie});}
     snapshot=null;owner=null;return new Dictionary<string,object>{{"ok",true},{"available",true},{"authenticated",false}};
    }
    var doc=await Status(cookie,true).ConfigureAwait(false);
    if(action=="acknowledge"){
     object id,agreed;var n=doc["moderation"]as Dictionary<string,object>;
     if(n==null||!payload.TryGetValue("punishmentId",out id)||Convert.ToInt64(id)!=Convert.ToInt64(n["id"])||!payload.TryGetValue("isAgreed",out agreed)||!(agreed is bool)||(bool)agreed!=true||Convert.ToString(n["kind"])=="permanent"||!n.ContainsKey("canReactivate")||!Object.Equals(n["canReactivate"],true))return Result(false,true);
     // User identity comes from the authenticated status, never caller input.
     var result=await Post(cookie,"/services/www/another-client/moderation/acknowledge",new Dictionary<string,object>{{"punishmentId",n["id"]},{"PunishedUserId",doc["punishedUserId"]},{"isAgreed",true}}).ConfigureAwait(false);
     if(!result.ContainsKey("reactivated")||!Object.Equals(result["reactivated"],true))return Result(false,true);
     doc=await Fetch(cookie).ConfigureAwait(false); // A newer overlapping sanction still blocks.
    }
    if(cookie!=Cookie())return Result(false,false);
    var r=Result(true,true);r["authenticated"]=true;r["snapshot"]=doc;return r;
   }catch(Exception ex){if(lastFailure==null)Failure("STATUS_ERROR_"+ex.GetType().Name);return Result(false,false);}finally{serial.Release();}
  }
  async Task<Dictionary<string,object>> Post(string cookie,string path,Dictionary<string,object> body){
   string csrf=null;for(int i=0;i<2;i++){
    using(var req=new HttpRequestMessage(HttpMethod.Post,origin+path)){
     req.Headers.TryAddWithoutValidation("Cookie",cookie);if(csrf!=null)req.Headers.TryAddWithoutValidation("x-csrf-token",csrf);
     req.Content=new StringContent(Json().Serialize(body),Encoding.UTF8,"application/json");
     using(var res=await http.SendAsync(req,stop.Token).ConfigureAwait(false)){
      if(cookie!=Cookie())throw new InvalidOperationException();System.Collections.Generic.IEnumerable<string> values;
      if(i==0&&res.StatusCode==HttpStatusCode.Forbidden&&res.Headers.TryGetValues("x-csrf-token",out values)){foreach(var value in values){csrf=value;break;}continue;}
      res.EnsureSuccessStatusCode();return await Read(res).ConfigureAwait(false);
     }
    }
   }throw new InvalidOperationException();
  }
  public void Dispose(){if(disposed)return;disposed=true;stop.Cancel();http.Dispose();}
 }
 static class Dates{internal static long ToUnixTimeMillisecondsCompat(this DateTimeOffset value){return (long)(value.UtcDateTime-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalMilliseconds;}}
}
