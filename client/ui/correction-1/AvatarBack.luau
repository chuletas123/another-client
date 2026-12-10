local core=game:GetService("CorePackages")
local React=require(core.Packages.React)
local Roblox=require(core.Packages.ReactRoblox)
local registry=require(core.Workspace.Packages.LocalStorage)
local useStyle=require(core.Packages.UIBlox).Core.Style.useStyle
local Foundation=require(core.Packages.Foundation)
local icons=require(core.Packages.BuilderIcons)
local Hooks=require(core.Workspace.Packages.RoactUtils).Hooks.RoactRodux
local surfaces=SURFACE_POLICY()
return function(original)
 local function Back()
  local shell=registry._acHomeShellV2
  local store=Hooks.useStore()
  local style=useStyle()
  local _,update=React.useState(0)
  React.useEffect(function()
   if not shell then return nil end
   local connection=shell.subscribe(function()update(shell.revision)end)
   return function()connection:Disconnect()end
  end,{shell})
  if not shell or not shell.account or game.PlaceId~=0 or not surfaces.avatar(shell.page)then return nil end
  local function back()
   shell.sound("retroceder")
   local history=store:getState().Navigation.history or{}
   local branch=history[#history]or{}
   if #history>1 or #branch>1 then
    store:dispatch(require(core.Workspace.Packages.NavigationRodux).Thunks.NavigateBack())
   else
    store:dispatch(require(game:GetService("CoreGui").RobloxGui.Modules.LuaApp.Thunks.NavigateToRoute)({{name="Home"}}))
   end
  end
  return Roblox.createPortal({AvatarBack=React.createElement("ScreenGui",{Name="AnotherClientAvatarBack",DisplayOrder=46,IgnoreGuiInset=true,ResetOnSpawn=false},
   {Button=React.createElement("ImageButton",{Name="BackFromAvatarEditor",Size=UDim2.fromOffset(42,42),Position=UDim2.fromOffset(14,8),
    BackgroundColor3=style.Theme.BackgroundDefault.Color,BackgroundTransparency=.12,AutoButtonColor=true,BorderSizePixel=0,Image="",
    [React.Event.Activated]=back},{Corner=React.createElement("UICorner",{CornerRadius=UDim.new(1,0)}),
    Icon=React.createElement(Foundation.Icon,{name=icons.Icon.ArrowLargeLeft,variant=icons.IconVariant.Regular,size=24,
     AnchorPoint=Vector2.new(.5,.5),Position=UDim2.fromScale(.5,.5),style={Color3=style.Theme.TextEmphasis.Color,Transparency=0}})})})},game:GetService("CoreGui"))
 end
 return function(props)
  local native=table.clone(props)
  local children=table.clone(props.children or{})
  children.AvatarBack=React.createElement(Back)
  native.children=children
  return React.createElement(original,native)
 end
end
