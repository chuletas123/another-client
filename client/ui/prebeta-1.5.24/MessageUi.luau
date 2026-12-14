-- Local visual helpers. All text stays plain UTF-8; icons come from the client.
return function(deps)
 local React=deps.React
 local e=React.createElement
 local api=deps.getRuntime()
 local helpers={}
 function helpers.useRevision()
  local _,setRevision=React.useState(api.revision or 0)
  React.useEffect(function()
   local link=api.subscribe(function()setRevision(api.revision or 0)end)
   return function()link:Disconnect()end
  end,{api})
 end
 function helpers.colors(style)
  local t=style.Theme
  local bg=t.BackgroundDefault.Color
  local fg=(t.TextEmphasis or t.TextDefault).Color
  return {background=bg,text=fg,muted=(t.TextMuted or t.TextDefault).Color,
   surface=bg:Lerp(fg,.10),soft=bg:Lerp(fg,.055),accent=(t.SystemPrimaryDefault or t.ContextualPrimaryDefault or t.TextEmphasis).Color}
 end
 function helpers.corner(radius)
  return e("UICorner",{CornerRadius=UDim.new(0,radius)})
 end
 function helpers.label(text,color,size,props)
  local p={BackgroundTransparency=1,BorderSizePixel=0,Text=text or "",TextColor3=color,
   TextSize=size or 14,Font=Enum.Font.BuilderSans,RichText=false,TextXAlignment=Enum.TextXAlignment.Left,
   TextYAlignment=Enum.TextYAlignment.Center,TextTruncate=Enum.TextTruncate.AtEnd,Size=UDim2.fromScale(1,1)}
  for k,v in pairs(props or {})do p[k]=v end
  return e("TextLabel",p)
 end
 function helpers.other(row)
  if not row then return {} end
  if type(row.otherUser)=="table"then return row.otherUser end
  for _,user in ipairs(row.participants or {})do
   if tonumber(user.id or user.userId)~=tonumber(api.account)then return user end
  end
  return {id=row.otherUserId}
 end
 function helpers.name(row)
  local who=helpers.other(row)
  return who.displayName or who.username or who.name or row.otherDisplayName or row.otherUsername or ""
 end
 function helpers.useFade(ref,key)
  React.useLayoutEffect(function()
   if not ref.current or not deps.createActor then return nil end
   local actor=deps.createActor(ref.current)
   actor.set({GroupTransparency=.75})
   actor.to({GroupTransparency=0},.18)
   return function()actor.destroy()end
  end,{key})
 end
 function helpers.button(text,onActivated,colors,props)
  local disabled=props and props.disabled==true
  local scale=nil
  local motion=nil
  local function destroy()
   if motion then motion.destroy();motion=nil end
  end
  local function pressed()
   if not scale or not deps.createActor then return end
   destroy()
   local actor=deps.createActor(scale)
   motion=actor
   actor.to({Scale=.96},.06,function()
    if motion~=actor then return end
    actor.to({Scale=1},.20,function()
     if motion==actor then destroy()end
    end,Enum.EasingStyle.Back)
   end)
  end
  local p={Text="",AutoButtonColor=false,BorderSizePixel=0,BackgroundColor3=colors.soft,
   BackgroundTransparency=.10,Size=UDim2.fromScale(.5,1),Selectable=not disabled,Active=not disabled,
   [React.Event.Activated]=function()
    if disabled then return end
    pressed()
    if api.sound then api.sound("action")end
    onActivated()
   end}
  for k,v in pairs(props or {})do if k~="disabled"then p[k]=v end end
  return e("TextButton",p,{Corner=helpers.corner(10),Label=helpers.label(text,colors.text,14,{TextXAlignment=Enum.TextXAlignment.Center,TextTransparency=if disabled then .55 else 0}),
   Scale=e("UIScale",{Scale=1,ref=function(value)if value==nil then destroy()end;scale=value end})})
 end
 return helpers
end
