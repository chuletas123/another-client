-- Append one native-styled action to each non-local player's Esc row.
return function(page,getRuntime,words)
 if type(page)~="table"or not page.Page or page._acMessageAction then return page end
 page._acMessageAction=true
 local api=getRuntime()
 local core=game:GetService("CoreGui")
 local packages=game:GetService("CorePackages").Workspace.Packages
 local players=game:GetService("Players")
 local utility=require(core.RobloxGui.Modules.Settings.Utility)
 local blocking=require(packages.BlockingUtility)
 local theme=require(core.RobloxGui.Modules.Settings.Theme)
 local locale=game:GetService("LocalizationService")
 local tween=game:GetService("TweenService")
 local alive,queued=true,false
 local links={}
 local buttons=setmetatable({},{__mode="k"})
 local function text()return words(locale.RobloxLocaleId).chat end
 local function sync()
  queued=false
  if not alive then return end
  for _,player in ipairs(players:GetPlayers())do
   if player~=players.LocalPlayer and player.UserId>0 then
    local row=page.Page:FindFirstChild("PlayerLabel"..player.Name,true)
    local parent=row and row:FindFirstChild("RightSideButtons")
    if parent then
     local button=parent:FindFirstChild("AnotherClientChat")
     if not button then
      button=utility:MakeStyledImageButton("AnotherClientChat","icons/menu/chat_off",
       UDim2.fromOffset(theme.ButtonHeight,theme.ButtonHeight),UDim2.fromOffset(24,24),function()
        if not alive or not player.Parent or blocking:IsPlayerBlockedByUserId(player.UserId)then return end
        api.sound("action")
        if page.HubRef then page.HubRef:SetVisibility(false)end
        api.open(player.UserId)
       end)
      button.Name="AnotherClientChat";button.LayoutOrder=4;button.Selectable=true;button.Parent=parent
      button:SetAttribute("AnotherClientLabel",text())
      local scale=Instance.new("UIScale");scale.Parent=button
      local motion=nil
      button.Activated:Connect(function()
       if motion then motion:Cancel();motion:Destroy()end
       scale.Scale=.93;motion=tween:Create(scale,TweenInfo.new(.22,Enum.EasingStyle.Back,Enum.EasingDirection.Out),{Scale=1});motion:Play()
      end)
      button.Destroying:Connect(function()if motion then motion:Cancel();motion:Destroy();motion=nil end end)
      buttons[button]=player
     end
     button.Visible=not blocking:IsPlayerBlockedByUserId(player.UserId)
     button:SetAttribute("AnotherClientLabel",text())
    end
   end
  end
 end
 local function defer()
  if queued or not alive then return end
  queued=true;task.defer(sync)
 end
 table.insert(links,page.Page.DescendantAdded:Connect(function(item)
  if item:IsA("GuiObject")then defer()end
 end))
 table.insert(links,players.PlayerAdded:Connect(defer))
 table.insert(links,api.subscribe(defer))
 table.insert(links,locale:GetPropertyChangedSignal("RobloxLocaleId"):Connect(defer))
 table.insert(links,page.Page:GetPropertyChangedSignal("Visible"):Connect(defer))
 table.insert(links,page.Page.Destroying:Connect(function()
  alive=false
  for _,link in ipairs(links)do link:Disconnect()end
 end))
 defer()
 return page
end
