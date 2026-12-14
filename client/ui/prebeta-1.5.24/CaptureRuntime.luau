return function(createController,registry,routes)
 if registry._acCaptureV2 then return registry._acCaptureV2 end
 local http=game:GetService("HttpService")
 local api=createController({delay=task.delay,cancel=function(t)pcall(task.cancel,t)end,id=function()return http:GenerateGUID(false)end,
  request=function(payload,callback)
   local done=false;local request,timer
   local function finish(ok,value)
    if done then return end;done=true
    if timer then pcall(task.cancel,timer);timer=nil end
    callback(ok,value)
   end
   timer=task.delay(5,function()if request then pcall(function()request:Cancel()end)end;finish(false,nil)end)
   local ok=pcall(function()
    request=http:RequestInternal({Url=routes._acOrigin.."/services/apis/another-client/client-capture",Method="POST",Timeout=4000,
     Headers={["Content-Type"]="application/json",Accept="application/json"},Body=http:JSONEncode(payload)})
    request:Start(function(success,response)
     local decoded,value=false,nil
     if success and type(response)=="table"and response.StatusCode==200 and type(response.Body)=="string"and #response.Body<=8192 then decoded,value=pcall(http.JSONDecode,http,response.Body)end
     finish(decoded,value)
    end)
   end)
   if not ok then finish(false,nil)end
  end,
 })
 registry._acCaptureV2=api
 -- One silent snapshot restores an ongoing recording after a data-model switch.
 -- Ready/absent sessions do not create an idle polling loop or a startup toast.
 if api.refresh then api.refresh()end
 local input=game:GetService("UserInputService")
 local actions=game:GetService("ContextActionService")
 local shot=Enum.KeyCode.One
 local printKey
 pcall(function()printKey=Enum.KeyCode.Print end)
 local function shortcut(_,state,event)
  if event.KeyCode==shot and not(input:IsKeyDown(Enum.KeyCode.LeftAlt)or input:IsKeyDown(Enum.KeyCode.RightAlt))then return Enum.ContextActionResult.Pass end
  local social=registry._acSocialMessagesV1
  if game.PlaceId==0 and not(social and social.account)then return Enum.ContextActionResult.Pass end
  if state~=Enum.UserInputState.Begin then return Enum.ContextActionResult.Sink end
  if input:GetFocusedTextBox()then return Enum.ContextActionResult.Pass end
  if event.KeyCode==Enum.KeyCode.F12 then api.toggleVideo()
  elseif event.KeyCode==shot then
   if not(input:IsKeyDown(Enum.KeyCode.LeftAlt)or input:IsKeyDown(Enum.KeyCode.RightAlt))then return Enum.ContextActionResult.Pass end
   api.action("screenshot")
  else api.action("screenshot")end
  return Enum.ContextActionResult.Sink
 end
 local keys={Enum.KeyCode.F12,shot};if printKey then table.insert(keys,printKey)end
 actions:BindCoreActionAtPriority("AnotherClientCaptureV2",shortcut,false,3000,table.unpack(keys))
 game.Destroying:Connect(function()actions:UnbindCoreAction("AnotherClientCaptureV2");api.close()end)
 return api
end
