using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using AnotherClient.Player;

class FirstRunDefaultsTests
{
    static int checks;
    static void Check(bool value,string name){if(!value)throw new Exception(name);checks++;}
    static string Hash(string file){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(file)));}
    static void Seed(string root,string origin,string mode,bool motion)
    {
        string folder=Path.Combine(root,OwnedProfileMigration.Partition(origin));Directory.CreateDirectory(folder);
        var storage=new Dictionary<string,string>{{"Theme",mode},{"AcVisualTheme","Default"},{"AcHolidaySnowV1","0"},{"AcHolidayLightsV1","0"},{"UnrelatedPreference","retained"}};
        if(motion)storage["AcReducedMotionChoiceV1"]="1";
        var value=new Dictionary<string,object>{{"schemaVersion",1},{"origin",origin},{"storage",storage},
            {"cookies",new Dictionary<string,string>{{"AnotherClientSession","synthetic-fixture-session"}}},
            {"expires",new Dictionary<string,string>{{"AnotherClientSession",DateTime.UtcNow.AddDays(1).Ticks.ToString()}}}};
        byte[] plain=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(value));
        File.WriteAllBytes(Path.Combine(folder,"profile.bin"),ProtectedData.Protect(plain,Encoding.UTF8.GetBytes("AcPlayer.Profile.v1\n"+origin),DataProtectionScope.CurrentUser));
        Array.Clear(plain,0,plain.Length);
    }
    static int Main(string[] args){try{
        foreach(var pair in new[]{"es-MX|es-mx","es-ES|es-es","es-AR|es-mx","en-US|en-us","en-GB|en-us","pt-PT|pt-br","fr-CA|fr-fr","de-DE|de-de","zh-HK|zh-tw","zh-Hant-TW|zh-tw","zh-CN|zh-cn","ja-JP|ja-jp","ko-KR|ko-kr","ar-SA|ar-001","uk-UA|uk-ua","xx-YY|en-us"}){
            string[] parts=pair.Split('|');Check(FirstRunDefaults.LocaleFor(parts[0])==parts[1],"Windows language mapping "+parts[0]);
        }
        foreach(string mode in new[]{"Light","Dark","System"}){
            var values=new Dictionary<string,string>{{"Theme",mode},{"AcVisualTheme","Default"},{"CookieSentinel","untouched"}};
            Check(FirstRunDefaults.Apply(values,"es-MX"),"first upgrade initializes");
            Check(values["AcVisualTheme"]=="LavaGlow"&&values["Theme"]==mode,"native mode retained");
            Check(values["AcHolidaySnowV1"]=="1"&&values["AcHolidayLightsV1"]=="1"&&values["AcReducedMotionChoiceV1"]=="0","initial decoration and motion choices");
            Check(values["AcPreferredLocaleV1"]=="es-mx"&&values["CookieSentinel"]=="untouched","initial language and unrelated data");
            values["AcVisualTheme"]="PolarFreeze";values["AcHolidaySnowV1"]="0";values["AcReducedMotionChoiceV1"]="1";values["AcPreferredLocaleV1"]="fr-fr";
            Check(!FirstRunDefaults.Apply(values,"de-DE"),"subsequent boot is idempotent");
            Check(values["AcVisualTheme"]=="PolarFreeze"&&values["AcHolidaySnowV1"]=="0"&&values["AcReducedMotionChoiceV1"]=="1"&&values["AcPreferredLocaleV1"]=="fr-fr","manual choices survive restart");
        }
        string root=Path.GetFullPath(args[0]);if(Directory.Exists(root))throw new Exception("Use a fresh isolated profile fixture.");Directory.CreateDirectory(root);
        const string oldOrigin="https://163.245.199.221",newOrigin="https://185.249.196.117";
        Seed(root,oldOrigin,"Light",false);
        string oldFile=Path.Combine(root,OwnedProfileMigration.Partition(oldOrigin),"profile.bin");string oldHash=Hash(oldFile);
        string next=Path.Combine(root,OwnedProfileMigration.Partition(newOrigin));Directory.CreateDirectory(next);
        Check(OwnedProfileMigration.TryMigrate(root,newOrigin),"known public profile migration");
        Check(Hash(oldFile)==oldHash,"old encrypted profile preserved");
        string target=Path.Combine(next,"profile.bin"),newHash=Hash(target);
        Check(!OwnedProfileMigration.TryMigrate(root,newOrigin)&&Hash(target)==newHash,"current profile never overwritten");
        Check(!OwnedProfileMigration.TryMigrate(root,"https://example.com"),"foreign origin refused");
        // Run the actual patched constructor against synthetic data only.
        var assembly=Assembly.LoadFile(Path.GetFullPath(args[1]));
        var type=assembly.GetType("AnotherClient.Player.PlayerIdentityProfile",true);
        object profile=Activator.CreateInstance(type,new object[]{root,newOrigin});
        try{
            var storage=(Dictionary<string,string>)type.GetField("storage",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(profile);
            Check(storage["Theme"]=="Light"&&storage["AcVisualTheme"]=="LavaGlow","actual constructor keeps mode and applies theme");
            Check(storage["AcHolidaySnowV1"]=="1"&&storage["AcReducedMotionChoiceV1"]=="0","actual defaults hook executes");
            string cookies=(string)type.GetMethod("SessionHeader").Invoke(profile,null);
            Check(cookies=="AnotherClientSession=synthetic-fixture-session","session retained through actual loader");
            Check(storage["UnrelatedPreference"]=="retained","unrelated preference retained");
        }finally{((IDisposable)profile).Dispose();}
        // A second fixture exercises the migration hook inside the constructor.
        string direct=Path.Combine(root,"constructor-migration");Directory.CreateDirectory(direct);Seed(direct,oldOrigin,"Dark",true);
        profile=Activator.CreateInstance(type,new object[]{direct,newOrigin});
        try{
            var storage=(Dictionary<string,string>)type.GetField("storage",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(profile);
            Check(storage["Theme"]=="Dark"&&storage["AcVisualTheme"]=="LavaGlow"&&storage["AcReducedMotionChoiceV1"]=="1","actual migration preserves earlier manual motion opt-in");
            Check((string)type.GetMethod("SessionHeader").Invoke(profile,null)=="AnotherClientSession=synthetic-fixture-session","constructor migration preserves the session");
        }finally{((IDisposable)profile).Dispose();}
        Console.WriteLine("PASS: "+checks+" Windows language, one-time defaults, encrypted migration and actual profile-constructor checks; synthetic isolated profiles only.");return 0;
    }catch(Exception e){while(e is TargetInvocationException&&e.InnerException!=null)e=e.InnerException;Console.Error.WriteLine(e);return 1;}}
}
