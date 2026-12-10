local core=game:GetService("CorePackages")
local React=require(core.Packages.React)
local registry=require(core.Workspace.Packages.LocalStorage)
return function(original)
 return function(props)
  local _,update=React.useState(0)
  React.useEffect(function()
   local event=registry._acCompleteAvatarPortraitChanged
   if not event then event=Instance.new("BindableEvent");registry._acCompleteAvatarPortraitChanged=event end
   local connection=event.Event:Connect(function()update(function(value)return value+1 end)end)
   return function()connection:Disconnect()end
  end,{})
  local native=props
  local image=props.Image
  local published=registry._acCompleteAvatarPortrait
  if game.PlaceId==0 and type(image)=="string"and published then
   local id=string.match(image,"^rbxthumb://type=AvatarHeadShot&id=(%d+)&")
   if id==tostring(published.userId)then native=table.clone(props);native.Image=published.head end
  end
  return React.createElement(original,native)
 end
end
