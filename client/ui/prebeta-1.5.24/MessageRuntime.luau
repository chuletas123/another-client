return function(createController,policy)
 local core=game:GetService("CorePackages")
 local packages=core.Workspace.Packages
 local registry=require(packages._Workspace.AppChat.LocalStorage)
 if registry._acSocialMessagesV1 then return registry._acSocialMessagesV1 end
 local http=game:GetService("HttpService")
 local routes=require(core.Packages.UrlBuilder).UrlBase
 local function storage()return registry._acAppStorage end
 local receiver=nil
 local function key(account)return "AcMessageCursorV1:"..string.format("%.0f",account)end
 local env={spawn=task.spawn,defer=task.defer,delay=task.delay,cancel=function(timer)pcall(task.cancel,timer)end,
  request=function(method,path,payload)
   assert(type(routes._acOrigin)=="string"and type(routes._acApiRequest)=="function")
   local raw=routes._acApiRequest(method,routes._acOrigin.."/services/www/another-client/social/"..path,
    if payload then http:JSONEncode(payload)else nil)
   assert(type(raw)=="string"and #raw<=1048576)
   local value=http:JSONDecode(raw);assert(type(value)=="table");return value
  end,
  loadCursor=function(account)local s=storage();return if s then s:GetItem(key(account))else nil end,
  saveCursor=function(account,cursor)
   local s=storage();if s then s:SetItem(key(account),cursor);s:Flush()end
  end,
  connectRealtime=function(callback)
   if receiver then pcall(function()receiver:disconnect()end);receiver=nil end
   receiver=require(packages._Workspace.AppChat.RealtimeDelivery).RobloxEventReceiver.new(game:GetService("NotificationService"))
   local connection=receiver:observeEvent("AnotherClientMessages",callback)
   return {Disconnect=function()
    if connection then
     pcall(function()if connection.Disconnect then connection:Disconnect()elseif connection.disconnect then connection:disconnect()end end)
     connection=nil
    end
    if receiver then pcall(function()receiver:disconnect()end);receiver=nil end
   end}
  end,
 }
 local api=createController(env,policy)
 function api.sound(kind)
  local audio=registry._acUiAudioV1
  if audio and audio.intent then pcall(audio.intent,kind or"action")end
 end
 registry._acSocialMessagesV1=api
 local focus=game:GetService("UserInputService").WindowFocused:Connect(api.wake)
 game.Destroying:Connect(function()focus:Disconnect();api.start(nil)end)
 return api
end
