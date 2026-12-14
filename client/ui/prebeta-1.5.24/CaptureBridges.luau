-- Keep the navigation metadata/ref and isolate capture rendering from Home.
return function(deps,view,registry,env)
 local React=deps.React
 local e=React.createElement
 local api={}
 local Boundary=React.Component:extend("AnotherClientCaptureBoundary")
 function Boundary:init()self.state={failed=false}end
 function Boundary.getDerivedStateFromError(err)
  env.warn("[ACCaptureUI] "..tostring(err));return {failed=true}
 end
 function Boundary:render()
  if self.state.failed then return nil end
  return e(React.Fragment,nil,self.props.children)
 end
 function api.provide(element)
  -- This shipped AppStyleProvider calls RoactCompat.oneChild, which accepts a
  -- keyed children table containing ONE React element; a portal is not one.
  return e(Boundary,nil,{Content=e(deps.UIBlox.App.Style.AppStyleProvider,
   {style={themeName="Dark"}},{Content=element})})
 end
 function api.startHud()
  if registry._acCaptureHudV2 then return end
  local host=env.createHost()
  local root=deps.ReactRoblox.createRoot(host)
  registry._acCaptureHudV2={root=root,host=host}
  root:render(api.provide(e(React.Fragment,nil,{Hud=deps.portal(e(view.Hud))})))
  env.onDestroy(function()root:unmount();host:Destroy();registry._acCaptureHudV2=nil end)
 end
 function api.wrapHome(native)
  local wrapped=React.forwardRef(function(props,ref)
   React.useEffect(function()api.startHud()end,{})
   React.useEffect(function()
    local home=registry._acHomeShellV2
    if not home or not home.subscribe or not env.homeReady then return nil end
    local reported=false
    local function changed()
     local user=(home.snapshot or{}).user
     if not reported and home.active and home.account and user and next(home.games or{})then
      reported=true;env.homeReady()
     end
    end
    local link=home.subscribe(changed)
    env.defer(changed)
    return function()link:Disconnect()end
   end,{})
   local forwarded=table.clone(props);forwarded.ref=ref
   return e(React.Fragment,nil,{
    Native=e(native,forwarded),
    Captures=e(Boundary,nil,{Content=e(view.Home)}),
   })
  end)
  -- ForwardRef's identity/render stay ours; native static configuration stays
  -- attached so the existing navigator and authenticated Home remain intact.
  if type(native)=="table"then
   for key,value in pairs(native)do
    if key~="$$typeof"and key~="render"and key~="type"and key~="compare"then wrapped[key]=value end
   end
  end
  wrapped.router=native.router
  return wrapped
 end
 return api
end
