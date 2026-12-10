-- Use the client's working item-image route, avoiding the failing rbxthumb
-- Asset resolver. Native sizing, rounded corners, skeleton and ref stay intact.
local core=game:GetService("CorePackages")
local React=require(core.Packages.React)
local registry=require(core.Workspace.Packages.LocalStorage)
local UrlBase=require(core.Packages.UrlBuilder).UrlBase
local resolve=THUMBNAIL_RESOLVER(registry,UrlBase,game:GetService("HttpService"))
return function(original)
 return React.forwardRef(function(props,ref)
  local url=props.url
  local assetId
  if game.PlaceId==0 and type(url)=="string"and string.sub(url,1,11)=="rbxthumb://"then
   local kind,id
   for entry in string.gmatch(string.sub(url,12),"[^&]+")do
    local key,value=string.match(entry,"^([^=]+)=(.*)$")
    if key=="type"then kind=value elseif key=="id"then id=value end
   end
   if kind=="Asset"and id and string.match(id,"^[1-9][0-9]*$")then
    assetId=id
   end
  end
  local resolved,setResolved=React.useState({id=assetId,url=if assetId then resolve.get(assetId)else nil})
  React.useEffect(function()
   setResolved({id=assetId,url=if assetId then resolve.get(assetId)else nil})
   if not assetId then return nil end
   return resolve.subscribe(assetId,function(value)setResolved({id=assetId,url=value})end)
  end,{assetId})
  local native=props
  local image=if assetId then resolve.get(assetId)or (if resolved.id==assetId then resolved.url else nil)else nil
  if assetId then native=table.clone(props);native.url=image or""end
  if ref then native=table.clone(native);native.ref=ref end
  return React.createElement(original,native)
 end)
end
