-- Message surfaces follow the saved app palette even while native Esc uses dark.
return function(React,useNativeStyle,registry,codec)
 local storageKey="AcMessagePaletteV1"
 local function saved(storage)
  if not storage or not codec then return nil end
  local ok,value=pcall(function()
   local raw=storage:GetItem(storageKey)
   if type(raw)~="string"or #raw>4096 then return nil end
   local record=codec.decode(raw)
   if type(record)~="table"or record.schemaVersion~=1 or(record.mode~="Light"and record.mode~="Dark")or type(record.background)~="table"then return nil end
   for i=1,3 do local v=record.background[i];if type(v)~="number"or v<0 or v>1 or v~=v then return nil end end
   return record
  end)
  return if ok then value else nil
 end
 return function()
  local native=useNativeStyle()
  local themes=registry._acVisualThemes
  local storage=registry._acAppStorage
  local _,update=React.useState(0)
  React.useEffect(function()
   local links={}
   local function changed()update(function(value)return value+1 end)end
   if themes and themes.subscribe then table.insert(links,themes.subscribe(changed))end
   if storage and storage.ItemWasSet then table.insert(links,storage.ItemWasSet:Connect(function(key)if key==storageKey then changed()end end))end
   return function()for _,link in ipairs(links)do link:Disconnect()end end
  end,{themes,storage})
  local selected,record=nil,nil
  if themes and themes.getTheme and themes.getPalette then
   selected=themes.getTheme()
   local mode=themes.getColorMode and themes.getColorMode()or"Dark"
   local light=mode=="Light"or mode=="light"
   local palette=if selected and selected~="Default"then themes.getPalette(selected,light)else nil
   local bg=palette and palette.background or(selected=="Default"and native.Theme.BackgroundDefault.Color)
   if bg then record={schemaVersion=1,mode=if light then "Light"else "Dark",theme=selected,background={bg.R,bg.G,bg.B}}end
  end
  local shared=record
  local signature=if shared then shared.mode..":"..tostring(shared.theme)..":"..table.concat(shared.background,",")else ""
  React.useEffect(function()
   if not shared or not storage or not codec then return end
   pcall(function()
    local raw=codec.encode(shared)
    if storage:GetItem(storageKey)~=raw then storage:SetItem(storageKey,raw);storage:Flush()end
   end)
  end,{storage,signature})
  if selected=="Default"then return native end
  record=record or saved(storage)
  if not record then return native end
  local light=record.mode=="Light"
  local bg=Color3.new(record.background[1],record.background[2],record.background[3])
  local theme=table.clone(native.Theme)
  local fg=if light then Color3.fromRGB(30,31,36)else Color3.fromRGB(241,242,245)
  local muted=if light then Color3.fromRGB(87,90,100)else Color3.fromRGB(183,186,195)
  local function tint(key,color)
   local value=theme[key]
   if type(value)=="table"then value=table.clone(value);value.Color=color;theme[key]=value end
  end
  tint("BackgroundDefault",bg)
  tint("TextEmphasis",fg);tint("TextDefault",fg);tint("TextMuted",muted)
  local result=table.clone(native);result.Theme=theme;return result
 end
end
