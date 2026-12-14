return function(native,deps,view)
 local root
 local function mount(page,visible)
  if not root then root=deps.ReactRoblox.createRoot(page)end
  root:render(deps.provide(deps.React.createElement(view.Panel,{visible=visible,close=function()if native.HubRef then native.HubRef:SetVisibility(false,true)end end})))
 end
 -- Replace legacy recording controls before SetHub connects any engine events.
 function native:SetHub(hub)
  self.HubRef=hub
  for _,child in ipairs(self.Page:GetChildren())do if child:IsA("GuiObject")or child:IsA("UIListLayout")then child:Destroy()end end
  self.Page.AutomaticSize=Enum.AutomaticSize.None
  local function resize()self.Page.Size=UDim2.new(1,0,0,math.max(180,hub.PageViewClipper.AbsoluteSize.Y-20))end
  resize()
  hub.PageViewClipper:GetPropertyChangedSignal("AbsoluteSize"):Connect(resize)
  self.TabHeader.TabLabel.Title.Text=deps.getWords().title
  self.TabHeader.TabLabel.Title.AutoLocalize=false
  mount(self.Page,false)
 end
 native.IsRecording=function()return deps.api.state.recording==true end
 native.Displayed.Event:Connect(function()mount(native.Page,true)end)
 native.Hidden.Event:Connect(function()mount(native.Page,false)end)
 game:GetService("LocalizationService"):GetPropertyChangedSignal("RobloxLocaleId"):Connect(function()native.TabHeader.TabLabel.Title.Text=deps.getWords().title end)
 return native
end
