return function(createController,registry,routes)
 if registry._acModerationV2 then return registry._acModerationV2 end
 local http=game:GetService("HttpService");local api
 local function parseDate(value)
  if type(value)=="number"and value==value and value>=0 then return value end
  if type(value)=="string"then local ok,date=pcall(DateTime.fromIsoDate,value);if ok and date then return date.UnixTimestampMillis end end
  return nil
 end
 api=createController({clock=os.clock,date=parseDate,delay=task.delay,cancel=function(t)pcall(task.cancel,t)end,
  nativeLogout=function()if api.nativeLogout then task.spawn(api.nativeLogout);return true end;return false end,
  loggedOut=function()pcall(function()game:Shutdown()end)end,
  request=function(payload,callback)
   local done=false;local request,timer
   local function finish(ok,value)if done then return end;done=true;if timer then pcall(task.cancel,timer)end;callback(ok,value)end
   timer=task.delay(12,function()if request then pcall(function()request:Cancel()end)end;finish(false,nil)end)
   local ok=pcall(function()
    request=http:RequestInternal({Url=routes._acOrigin.."/services/apis/another-client/client-moderation",Method="POST",Timeout=10000,
     Headers={["Content-Type"]="application/json",Accept="application/json"},Body=http:JSONEncode(payload)})
    request:Start(function(success,response)
     local good,value=false,nil
     if success and type(response)=="table"and response.StatusCode==200 and type(response.Body)=="string"and #response.Body<=65536 then good,value=pcall(http.JSONDecode,http,response.Body)end
     finish(good,value)
    end)
   end)
   if not ok then finish(false,nil)end
  end,
 })
 registry._acModerationV2=api
 game:GetService("UserInputService").WindowFocused:Connect(api.refresh)
 game.Destroying:Connect(api.close)
 api.start();return api
end
