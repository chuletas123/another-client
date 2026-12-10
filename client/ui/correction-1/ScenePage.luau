return function(React,runtime)
 local surfaces=(function()
return function()
 local policy={}
 function policy.avatar(page)
  return type(page)=="string"and (string.sub(page,1,16)=="AvatarExperience"or page=="AvatarEditor"or page=="Catalog")
 end
 function policy.overlay(page)
  return page=="ProfilePlatform"or page=="ViewProfile"or page=="ViewUserProfile"
 end
 function policy.transparent(page)return policy.avatar(page)or policy.overlay(page)end
 return policy
end

end)()()
 local registry=require(game:GetService("CorePackages").Workspace.Packages.LocalStorage)
 local useStyle=require(game:GetService("CorePackages").Packages.UIBlox).Core.Style.useStyle
 return function(props)
  local style=useStyle()
  local shell=registry._acHomeShellV2
  local themed=shell and shell.account and game.PlaceId==0 and not surfaces.transparent(props.page)
  local overlay=surfaces.overlay(props.page)
  local ref=React.useRef(nil)
  local fade=props.page~="HomeContainer"and not surfaces.transparent(props.page)
  React.useLayoutEffect(function()
   local frame=ref.current;if not frame then return nil end
   local motion=runtime.actor(frame)
   local opacity=if fade then runtime.actor(frame)else nil
   if props.active==false then
    frame.Position=UDim2.fromScale(.5,.5);if fade then frame.GroupTransparency=0 end
    return function()motion.destroy();if opacity then opacity.destroy()end end
   end
   local shell=registry._acHomeShellV2
   local direction=if props.page=="Home"or props.page=="HomeContainer"then 1 else shell and shell.routeDirection or props.direction or 1
   motion.set({Position=UDim2.new(.5,direction*78,.5,0)})
   motion.to({Position=UDim2.fromScale(.5,.5)},.46)
   if opacity then opacity.set({GroupTransparency=.55});opacity.to({GroupTransparency=0},.18,nil,Enum.EasingStyle.Sine)end
   runtime.root=frame;runtime.page=props.page
   runtime.pulse({direction=direction})
   print("[ACVitaPolish] directional native page: "..tostring(props.page))
   return function()
    motion.destroy();if opacity then opacity.destroy()end
    if runtime.root==frame then runtime.root=nil;runtime.page=nil;runtime.pulse(false)end
   end
  end,{props.active,props.page,props.identity})
  if overlay then return React.createElement(props.component,props.nativeProps)end
  local content=React.createElement(if fade then "CanvasGroup"else "Frame",{Name="AnotherClientVitaPage",ref=ref,
   AnchorPoint=Vector2.new(.5,.5),Size=UDim2.fromScale(1,1),Position=UDim2.fromScale(.5,.5),BackgroundTransparency=1,BorderSizePixel=0,ClipsDescendants=true},
   {Content=React.createElement(props.component,props.nativeProps)})
  return React.createElement("Frame",{Name="AnotherClientTransitionBackdrop",Size=UDim2.fromScale(1,1),
   BackgroundColor3=style.Theme.BackgroundDefault.Color,BackgroundTransparency=if themed then 0 else 1,
   BorderSizePixel=0,ClipsDescendants=true},{Content=content})
 end
end
