return function(createController,uri)
 local core=game:GetService("CorePackages")
 local registry=require(core.Workspace.Packages.LocalStorage)
 if registry._acMenuMusicV1 then return registry._acMenuMusicV1 end
 local coreGui=game:GetService("CoreGui")
 local input=game:GetService("UserInputService")
 local http=game:GetService("HttpService")
 local requestGain=.27
 local runtime={}
 function runtime.attach(store)
  local alive,focused=true,true
  local ok,value=pcall(function()return input:IsWindowFocused()end)
  if ok then focused=value end
  local links={};local serial=0;local activeVoice=false
  local settings=nil
  pcall(function()settings=UserSettings():GetService("UserGameSettings")end)
  local function request(mode)
   serial+=1
   local master=1
   if settings then pcall(function()master=settings.MasterVolume end)end
   local payload={mode=mode,eventAt=DateTime.now().UnixTimestampMillis,sequence=serial,volume=requestGain*math.clamp(master,0,1)}
   local success=pcall(function()
    local handle=http:RequestInternal({Url=uri,Method="POST",Timeout=3000,Headers={["Content-Type"]="application/json",Accept="application/json"},Body=http:JSONEncode(payload)})
    handle:Start(function(done,response)
     if not alive and mode~="stop"then return end
     if not done or not response or response.StatusCode~=200 then warn("[ACMenuMusic] local playback request failed");return end
     local parsed,data=pcall(http.JSONDecode,http,response.Body)
     if parsed and data.ok then print("[ACMenuMusic] native "..mode.."; playing="..tostring(data.playing).."; gain=0.27")end
    end)
   end)
   if not success then warn("[ACMenuMusic] optional local transport unavailable")end
  end
  local controller=createController(function()
   return {play=function()activeVoice=true;request("play")end,pause=function()activeVoice=false;request("pause")end,destroy=function()activeVoice=false;request("stop")end}
  end)
  local function sync()
   if not alive then return end
   local state=store:getState()
   local theme=registry._acVisualThemes
   local allowed=theme and theme.canThemeState(state)==true
   local id=allowed and tonumber(state.LocalUserId)or nil
   if not id or id<=0 then id=nil end
   controller.update({account=id,allowed=allowed,inApp=game.PlaceId==0,focused=focused,
    joining=coreGui:FindFirstChild("AnotherClientContinuousGameLoading")~=nil})
  end
  local function safelySync()
   local success=pcall(sync)
   if not success then controller.destroy();warn("[ACMenuMusic] optional playback stopped safely")end
  end
  table.insert(links,store.changed:connect(safelySync))
  table.insert(links,game:GetPropertyChangedSignal("PlaceId"):Connect(safelySync))
  table.insert(links,input.WindowFocused:Connect(function()focused=true;safelySync()end))
  table.insert(links,input.WindowFocusReleased:Connect(function()focused=false;safelySync()end))
  local function loadingChanged(child)
   if child.Name=="AnotherClientContinuousGameLoading"then safelySync()end
  end
  table.insert(links,coreGui.ChildAdded:Connect(loadingChanged))
  table.insert(links,coreGui.ChildRemoved:Connect(loadingChanged))
  if settings then pcall(function()table.insert(links,settings:GetPropertyChangedSignal("MasterVolume"):Connect(function()if activeVoice then request("play")end end))end)end
  safelySync()
  print("[ACMenuMusic] encrypted Windows soundtrack attached")
  return function()
   if not alive then return end
   alive=false
   for _,link in ipairs(links)do pcall(function()link:Disconnect()end);pcall(function()link:disconnect()end)end
   controller.destroy()
  end
 end
 registry._acMenuMusicV1=runtime
 return runtime
end
