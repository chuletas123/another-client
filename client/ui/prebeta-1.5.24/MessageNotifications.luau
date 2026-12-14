-- Shared top-right position in Home and in experiences; native tween properties.
return function(deps)
 local React=deps.React
 local e=React.createElement
 local api=deps.getRuntime()
 local function round(r)return e("UICorner",{CornerRadius=UDim.new(0,r)})end
 local function label(text,color,size,props)
  local p={Text=text,TextColor3=color,TextSize=size,Font=Enum.Font.BuilderSans,RichText=false,
   BorderSizePixel=0,BackgroundTransparency=1,TextWrapped=false,TextTruncate=Enum.TextTruncate.AtEnd,
   TextXAlignment=Enum.TextXAlignment.Left,TextYAlignment=Enum.TextYAlignment.Center}
  for k,v in pairs(props or{})do p[k]=v end
  return e("TextLabel",p)
 end
 local function Notice(props)
  local ref,actor,closing=React.useRef(nil),React.useRef(nil),React.useRef(false)
  local event=props.event
  local function close(open)
   if closing.current then return end
   closing.current=true
   if open then api.sound("page");api.open(event.actor.id,event.conversationId,event.type=="MessageRequest")end
   if actor.current then
    actor.current.to({GroupTransparency=1,Position=UDim2.new(0,18,0,0)},.2,function()api.dismiss(event.id)end)
   else api.dismiss(event.id)end
  end
  React.useLayoutEffect(function()
   if not ref.current then return nil end
   local motion=deps.createActor(ref.current);actor.current=motion
   motion.set({GroupTransparency=1,Position=UDim2.new(0,28,0,-8)})
   motion.to({GroupTransparency=0,Position=UDim2.new(0,0,0,0)},.3,nil,Enum.EasingStyle.Quart)
   local timer=task.delay(7,function()close(false)end)
   return function()pcall(task.cancel,timer);actor.current=nil;motion.destroy()end
  end,{event.id})
  local style=props.style.Theme
  local bg=style.BackgroundDefault.Color
  local fg=(style.TextEmphasis or style.TextDefault).Color
  local muted=(style.TextMuted or style.TextDefault).Color
  local text=if event.type=="MessageRequest"then props.words.requestReceived else event.preview
  local who=event.actor
  local title=if who.displayName~=""and who.displayName~=who.name then who.displayName.."  @"..who.name else "@"..who.name
  return e("Frame",{Size=UDim2.new(1,0,0,76),BackgroundTransparency=1,BorderSizePixel=0,LayoutOrder=props.order},{
   Group=e("CanvasGroup",{Name="AppMessageNotice",ref=ref,Size=UDim2.fromScale(1,1),GroupTransparency=1,
    BackgroundColor3=bg:Lerp(fg,.1),BackgroundTransparency=.06,BorderSizePixel=0},{
    Corner=round(14),Stroke=e("UIStroke",{Color=fg,Transparency=.9,Thickness=1}),
    Button=e("TextButton",{Text="",AutoButtonColor=false,BackgroundTransparency=1,BorderSizePixel=0,Size=UDim2.fromScale(1,1),
     [React.Event.Activated]=function()close(true)end},{
     Avatar=e("ImageLabel",{Image="rbxthumb://type=AvatarHeadShot&id="..string.format("%.0f",who.id).."&w=150&h=150",
      Size=UDim2.fromOffset(44,44),Position=UDim2.fromOffset(12,16),ScaleType=Enum.ScaleType.Crop,
      BackgroundColor3=bg,BackgroundTransparency=.2,BorderSizePixel=0},{Corner=round(22)}),
     User=label(title,fg,14,{Position=UDim2.fromOffset(68,12),Size=UDim2.new(1,-112,0,25),Font=Enum.Font.BuilderSansBold}),
     Preview=label(text,muted,13,{Position=UDim2.fromOffset(68,37),Size=UDim2.new(1,-112,0,23)}),
     Icon=deps.icon("chats",19,muted,{Position=UDim2.new(1,-31,.5,-10)}),
    }),
   }),
  })
 end
 return function(props)
  local _,setRevision=React.useState(api.revision)
  React.useEffect(function()local link=api.subscribe(function()setRevision(api.revision)end);return function()link:Disconnect()end end,{})
  local style=deps.useStyle()
  local words=deps.words()
  if not api.account or api.account~=props.account then return nil end
  local children={Layout=e("UIListLayout",{SortOrder=Enum.SortOrder.LayoutOrder,Padding=UDim.new(0,8)})}
  if api.error then
   children.RequestError=e("TextButton",{Name="MessageRequestError",Text=words.requestError,
    TextWrapped=true,RichText=false,TextSize=14,Font=Enum.Font.BuilderSans,
    TextColor3=style.Theme.TextDefault.Color,BackgroundColor3=style.Theme.BackgroundDefault.Color,
    BackgroundTransparency=.06,BorderSizePixel=0,Size=UDim2.new(1,0,0,72),LayoutOrder=0,
    [React.Event.Activated]=function()api.error=nil;setRevision(function(value)return value+1 end);api.wake()end},
    {Corner=round(14),Padding=e("UIPadding",{PaddingLeft=UDim.new(0,14),PaddingRight=UDim.new(0,14)})})
  end
  for order,event in ipairs(api.notices)do children[event.id]=e(Notice,{event=event,style=style,words=words,order=order})end
  return deps.portal(e("ScreenGui",{Name="AnotherClientMessageNotifications",DisplayOrder=950,ResetOnSpawn=false,
   IgnoreGuiInset=true,ZIndexBehavior=Enum.ZIndexBehavior.Sibling},{
   Container=e("Frame",{Name="MessageNotices",Size=UDim2.new(1,-24,0,248),AnchorPoint=Vector2.new(1,0),
    Position=UDim2.new(1,-12,0,46),BackgroundTransparency=1,BorderSizePixel=0},{
    Max=e("UISizeConstraint",{MaxSize=Vector2.new(420,248)}),Notices=e("Frame",{Size=UDim2.fromScale(1,1),BackgroundTransparency=1,BorderSizePixel=0},children),
   }),
  }))
 end
end
