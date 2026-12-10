using System;
using System.Collections.Generic;

namespace AnotherClient.Player
{
    // Runs after loading the existing device profile. Never removes identity,
    // sessions, privacy settings, native light/dark mode or saved manual motion.
    public static class FirstRunDefaults
    {
        public static string LocaleFor(string language)
        {
            string value=(language??"en-US").Trim().ToLowerInvariant().Replace('_','-');
            string primary=value.Split('-')[0];
            if(primary=="es")return value=="es-es"?"es-es":"es-mx";
            if(primary=="de")return "de-de";
            if(primary=="fr")return "fr-fr";
            if(primary=="id")return "id-id";
            if(primary=="it")return "it-it";
            if(primary=="ja")return "ja-jp";
            if(primary=="ko")return "ko-kr";
            if(primary=="pt")return "pt-br";
            if(primary=="ru")return "ru-ru";
            if(primary=="th")return "th-th";
            if(primary=="zh")return value=="zh-tw"||value=="zh-hk"||value=="zh-mo"||value.StartsWith("zh-hant")?"zh-tw":"zh-cn";
            if(primary=="pl")return "pl-pl";
            if(primary=="vi")return "vi-vn";
            if(primary=="tr")return "tr-tr";
            if(primary=="ar")return "ar-001";
            if(primary=="nl")return "nl-nl";
            if(primary=="uk")return "uk-ua";
            return "en-us";
        }

        public static bool Apply(IDictionary<string,string> values,string windowsUiLanguage)
        {
            bool changed=false;
            if(!values.ContainsKey("AcPrebeta1520DefaultsV1")){
                values["AcVisualTheme"]="LavaGlow";
                values["AcHolidaySnowV1"]="1";
                values["AcHolidayLightsV1"]="1";
                // A deliberate earlier opt-in still persists, as requested.
                if(!values.ContainsKey("AcReducedMotionChoiceV1"))values["AcReducedMotionChoiceV1"]="0";
                values["AcPrebeta1520DefaultsV1"]="1";
                changed=true;
            }
            if(!values.ContainsKey("AcWindowsLocaleInitializedV1")){
                string locale=LocaleFor(windowsUiLanguage);
                values["AcPreferredLocaleV1"]=locale;
                values["RobloxLocaleId"]=locale;
                values["AcWindowsLocaleInitializedV1"]="1";
                changed=true;
            }
            return changed;
        }
    }
}
