return function(registry,UrlBase,http)
 if registry._acItemThumbnailResolverV2 then return registry._acItemThumbnailResolverV2 end
 local cache,pending,listeners,attempts={},{},{},{}
 local running=false
 local api={}
 local function pixels(row)
  if type(row)~="table"or row.state~="Completed"or type(row.imageUrl)~="string"then return nil end
  local hash=string.match(row.imageUrl,"[?&]v=([a-f0-9]+)")
  local id=tostring(row.targetId)
  if not hash or #hash~=64 or not string.match(id,"^[1-9][0-9]*$")then return nil end
  return id,"https://assetgame.roblox.com/thumbs/asset.ashx?localKind=item&id="..id.."&view=body&v="..hash
 end
 function api.get(id)
  local row=cache[id]
  return if row and os.clock()-row.at<120 then row.url else nil
 end
 local function pump()
  if running then return end
  running=true
  task.defer(function()
   while next(pending)do
    local ids,wanted={},{}
    for id in pairs(pending)do
     pending[id]=nil
     if listeners[id]and next(listeners[id])then table.insert(ids,id);wanted[id]=true end
     if #ids>=50 then break end
    end
    if #ids>0 then
     local ok,result=pcall(function()
      local raw=UrlBase._acApiRequest("GET",UrlBase._acOrigin.."/services/thumbnails/v1/assets?assetIds="..table.concat(ids,",").."&size=150x150&format=Png&isCircular=false")
      assert(type(raw)=="string"and #raw<=262144)
      return http:JSONDecode(raw)
     end)
     if ok and type(result)=="table"and type(result.data)=="table"then
      for _,row in ipairs(result.data)do
       local id,url=pixels(row)
       if id and wanted[id]then
        cache[id]={url=url,at=os.clock()};attempts[id]=nil;wanted[id]=nil
        for callback in pairs(listeners[id]or{})do callback(url)end
       end
      end
     end
     for id in pairs(wanted)do
      attempts[id]=(attempts[id]or 0)+1
      if attempts[id]<3 and listeners[id]and next(listeners[id])then pending[id]=true end
     end
     if next(pending)then task.wait(.25)end
    end
   end
   -- A bounded metadata cache; image bytes remain in the native content cache.
   local entries={}
   for id,row in pairs(cache)do table.insert(entries,{id=id,at=row.at})end
   table.sort(entries,function(a,b)return a.at>b.at end)
   for index=257,#entries do cache[entries[index].id]=nil end
   running=false
  end)
 end
 function api.subscribe(id,callback)
  listeners[id]=listeners[id]or{};listeners[id][callback]=true
  local value=api.get(id)
  if value then callback(value)else pending[id]=true;pump()end
  return function()
   if listeners[id]then listeners[id][callback]=nil;if not next(listeners[id])then listeners[id]=nil;attempts[id]=nil end end
  end
 end
 registry._acItemThumbnailResolverV2=api
 return api
end
