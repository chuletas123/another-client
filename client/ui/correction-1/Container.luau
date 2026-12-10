local core=game:GetService("CorePackages")
local React=require(core.Packages.React)
local registry=require(core.Workspace.Packages.LocalStorage)
local useStyle=require(core.Packages.UIBlox).Core.Style.useStyle
local surfaces=SURFACE_POLICY()
return function(original)
 return function(props)
  local style=useStyle()
  local shell=registry._acHomeShellV2
  local _,update=React.useState(0)
  React.useEffect(function()
   if not shell then return nil end
   local connection=shell.subscribe(function()update(shell.revision)end)
   return function()connection:Disconnect()end
  end,{shell})
  local element=original(props)
  if shell and shell.account and game.PlaceId==0 then
   local surface={Name="AnotherClientThemedNavigationSurface",Position=UDim2.fromOffset(0,0),Size=UDim2.fromScale(1,1),
    BackgroundColor3=style.Theme.BackgroundDefault.Color,BackgroundTransparency=if surfaces.transparent(shell.page)then 1 else 0,
    BorderSizePixel=0,ClipsDescendants=false}
   if element and element.type=="Frame"then return React.cloneElement(element,surface)end
   return React.createElement("Frame",surface,{Content=element})
  end
  return element
 end
end
