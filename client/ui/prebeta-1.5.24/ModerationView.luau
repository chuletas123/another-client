return function(deps)
 local React=deps.React;local e=React.createElement;local api=deps.api
 local function corner(n)return e("UICorner",{CornerRadius=UDim.new(0,n)})end
 local function label(value,color,size,p)
  local props={Text=tostring(value or""),TextColor3=color,Font=Enum.Font.BuilderSans,TextSize=size,RichText=false,TextWrapped=true,
   TextXAlignment=Enum.TextXAlignment.Left,TextYAlignment=Enum.TextYAlignment.Top,BackgroundTransparency=1,BorderSizePixel=0,Size=UDim2.new(1,0,0,0),AutomaticSize=Enum.AutomaticSize.Y}
  for k,v in pairs(p or{})do props[k]=v end;return e("TextLabel",props)
 end
 local function Action(p)
  local gradient=React.useRef(nil);local scale=React.useRef(nil)
  React.useEffect(function()
   if not p.primary or p.disabled or not gradient.current then return nil end
   local tween=deps.tween:Create(gradient.current,TweenInfo.new(5,Enum.EasingStyle.Linear,Enum.EasingDirection.InOut,-1),{Rotation=360})
   tween:Play();return function()tween:Cancel()end
  end,{p.primary,p.disabled})
  local colors={};for i=0,6 do table.insert(colors,ColorSequenceKeypoint.new(i/6,Color3.fromHSV(i/6,.7,.9)))end
  local function pop(value)if scale.current then deps.tween:Create(scale.current,TweenInfo.new(.14,Enum.EasingStyle.Quad,Enum.EasingDirection.Out),{Scale=value}):Play()end end
  return e("TextButton",{Name=p.name or"Action",Text=p.text,Font=Enum.Font.BuilderSansMedium,TextSize=15,TextColor3=if p.primary then Color3.new(1,1,1)else p.fg,
   TextTransparency=if p.disabled then .5 else 0,BackgroundColor3=if p.primary and not p.disabled then Color3.new(1,1,1)else p.bg,
   BackgroundTransparency=if p.disabled then .65 else 0,Size=p.size or UDim2.new(1,0,0,42),Position=p.position,AnchorPoint=p.anchor,LayoutOrder=p.order,
   BorderSizePixel=0,AutoButtonColor=false,Active=not p.disabled,Selectable=not p.disabled,
   [React.Event.MouseButton1Down]=function()if not p.disabled then pop(.985)end end,
   [React.Event.MouseButton1Up]=function()pop(1)end,[React.Event.MouseLeave]=function()pop(1)end,
   [React.Event.Activated]=function()if not p.disabled then deps.sound("action");p.onPress()end end},{
   Corner=corner(9),Scale=e("UIScale",{ref=scale}),Rainbow=if p.primary and not p.disabled then e("UIGradient",{ref=gradient,Color=ColorSequence.new(colors)})else nil,
  })
 end
 local function Details(p)
  local children={Layout=e("UIListLayout",{Padding=UDim.new(0,5),SortOrder=Enum.SortOrder.LayoutOrder}),
   Pad=e("UIPadding",{PaddingTop=UDim.new(0,15),PaddingBottom=UDim.new(0,15),PaddingLeft=UDim.new(0,16),PaddingRight=UDim.new(0,16)}),Corner=corner(10)}
  for i,row in ipairs(p.rows)do
   children["Field"..i]=e("Frame",{BackgroundTransparency=1,Size=UDim2.new(1,0,0,0),AutomaticSize=Enum.AutomaticSize.Y,LayoutOrder=i},{
    Layout=e("UIListLayout",{Padding=UDim.new(0,2)}),Title=label(row[1]..":",p.muted,15,{Font=Enum.Font.BuilderSansBold,LayoutOrder=1}),
    Value=label(row[2],p.muted,15,{LayoutOrder=2}),
   })
  end
  if p.more then children.More=e(Action,{name="ViewMore",text=p.more,onPress=api.expand,bg=p.bg:Lerp(p.fg,.08),fg=p.fg,order=50,size=UDim2.new(1,0,0,32)})end
  return e("Frame",{BackgroundColor3=p.bg,BorderSizePixel=0,Size=UDim2.new(1,0,0,0),AutomaticSize=Enum.AutomaticSize.Y,LayoutOrder=p.order},children)
 end
 local function View()
  local _,update=React.useState(api.revision);local _,tick=React.useState(0)
  local menu,setMenu=React.useState(false);local ref=React.useRef(nil)
  React.useEffect(function()local link=api.subscribe(function()update(api.revision)end);return function()link:Disconnect()end end,{})
  local state=api.state;local n=state.notice;local words=deps.words();local theme=deps.useStyle().Theme
  local bg=theme.BackgroundDefault.Color;local fg=theme.TextDefault.Color;local muted=(theme.TextMuted or theme.TextDefault).Color
  local light=fg.R+fg.G+fg.B<1.7;local panel=bg:Lerp(fg,if light then .025 else .04);local inset=panel:Lerp(fg,.045)
  React.useEffect(function()
   deps.block(state.locked)
   if not state.locked then return nil end
   local alive=true;local timer=nil
   local function nextTick()timer=task.delay(1,function()if not alive then return end;tick(function(v)return v+1 end);nextTick()end)end
   nextTick();return function()alive=false;if timer then pcall(task.cancel,timer)end;deps.block(false)end
  end,{state.locked})
  React.useEffect(function()
   if not ref.current then return nil end
   if state.phase=="in"then ref.current.GroupTransparency=1 end
   local tween=deps.tween:Create(ref.current,TweenInfo.new(if state.phase=="out"then .12 else .22,Enum.EasingStyle.Quad,Enum.EasingDirection.Out),{GroupTransparency=if state.phase=="out"then 1 else 0})
   tween:Play();return function()tween:Cancel()end
  end,{state.phase,state.step,state.locked})
  if not state.locked then return nil end
  local title=if not n then words.checking elseif n.kind=="suspended"then string.format(words.suspended,tostring(n.durationDays or""))else words[n.kind]
  local function line(value,order,bold,size)return label(value,if bold then fg else muted,size or 16,{LayoutOrder=order,Font=if bold then Enum.Font.BuilderSansBold else Enum.Font.BuilderSans})end
  local function date(value)if not value then return ""end;return deps.formatDate(value)end
  local content={Layout=e("UIListLayout",{Padding=UDim.new(0,14),SortOrder=Enum.SortOrder.LayoutOrder})}
  if state.step==1 then
   content.Title=e("Frame",{Size=UDim2.new(1,-42,0,0),AutomaticSize=Enum.AutomaticSize.Y,BackgroundTransparency=1,LayoutOrder=1},{
    Icon=deps.icon("TriangleExclamation",24,Color3.fromRGB(255,70,70),{Position=UDim2.fromOffset(0,2)}),
    Text=label(title,fg,22,{Position=UDim2.fromOffset(33,0),Size=UDim2.new(1,-33,0,0),Font=Enum.Font.BuilderSansBold}),
   })
   if n then
    content.Intro=line(words.intro,2,false,16);content.What=line(words.happened,3,true,17)
    local rows={{words.reason,n.reason or""}}
    if n.moderatorNote and n.moderatorNote~=""then table.insert(rows,{words.note,n.moderatorNote})end
    content.Reason=e(Details,{rows=rows,bg=inset,fg=fg,muted=muted,order=4})
    local activity=n.activity
    if type(activity)=="table"or n.createdAt then
     content.Latest=line(words.activity,5,true,17);local fields={}
     if activity and activity.assetName then table.insert(fields,{words.asset,activity.assetName})end
     if activity and activity.placeId then table.insert(fields,{words.place,tostring(activity.placeId)})end
     if activity and state.expanded and activity.assetId then table.insert(fields,{"ID",tostring(activity.assetId)})end
     if n.createdAt then table.insert(fields,{words.review,date(n.createdAt)})end
     content.Activity=e(Details,{rows=fields,bg=inset,fg=fg,muted=muted,order=6,more=if activity and activity.assetId then(if state.expanded then words.details else words.more)else nil})
    end
    content.Case=line(tostring(n.caseId or n.id),7,false,12)
   end
  else
   content.Rule=e("Frame",{Size=UDim2.new(1,0,0,4),BackgroundColor3=fg,BorderSizePixel=0,LayoutOrder=1},{Corner=corner(2)})
   content.Title=line(words.consequences,2,true,25);content.Explain=line(words.explain,3,false,17)
   if n and n.appealAvailable==true then content.Appeal=line(words.appealText,4,false,16)end
   if n and n.kind=="permanent"then content.Permanent=line(words.permanentText,5,true,16)end
  end
  if not state.available then content.Error=line(words.error,20,false,14);content.Retry=e(Action,{text=words.checking,bg=inset,fg=fg,order=21,disabled=state.busy,onPress=api.refresh})end
  local footerHeight=if state.step==1 then 76 else 168
  local footer={}
  if state.step==2 then
   local total=api.remaining();local days=math.floor(total/86400);local hours=math.floor(total%86400/3600);local mins=math.floor(total%3600/60);local secs=total%60
   local duration=if not state.remainingKnown then words.checking elseif days>0 then string.format("%d : %02d:%02d:%02d",days,hours,mins,secs)else string.format("%02d:%02d:%02d",hours,mins,secs)
   footer.Status=e("Frame",{Position=UDim2.fromOffset(0,8),Size=UDim2.new(1,0,0,46),BackgroundColor3=inset,BorderSizePixel=0},{Corner=corner(10),
    Icon=deps.icon("TriangleExclamation",20,Color3.fromRGB(236,179,30),{Position=UDim2.fromOffset(12,13)}),
    Text=label(if n and n.kind=="suspended"then words.suspension.."  "..words.remaining.."  "..duration else title,fg,14,{Position=UDim2.fromOffset(42,14),Size=UDim2.new(1,-56,0,20),AutomaticSize=Enum.AutomaticSize.None}),
   })
   if n and n.kind~="permanent"and n.canReactivate==true and state.available then
    footer.Agree=e("TextButton",{Text="",Position=UDim2.fromOffset(0,62),Size=UDim2.new(1,0,0,34),BackgroundTransparency=1,AutoButtonColor=false,
     [React.Event.Activated]=function()deps.sound("action");api.setAgreement(not state.agree)end},{
     Box=e("Frame",{Position=UDim2.fromOffset(0,5),Size=UDim2.fromOffset(24,24),BackgroundTransparency=1,BorderSizePixel=0},{Corner=corner(5),Stroke=e("UIStroke",{Color=muted,Thickness=1.5}),Check=if state.agree then deps.icon("Check",20,fg,{Position=UDim2.fromOffset(2,2)})else nil}),
     Text=label(words.understand,fg,15,{Position=UDim2.fromOffset(36,7),Size=UDim2.new(1,-36,0,24),AutomaticSize=Enum.AutomaticSize.None}),
    })
   end
  end
  local permanent=n and n.kind=="permanent"
  footer.Action=e(Action,{name="Continue",text=if permanent and state.step==2 then words.logout elseif state.step==2 and n and n.canReactivate then words.reactivate else words.continue,
   bg=inset,fg=fg,primary=true,disabled=if permanent and state.step==2 then state.busy elseif state.step==1 then not n or state.busy else not api.canAccept(),
   onPress=function()if state.step==1 then api.page(2)elseif permanent then api.logout()else api.acknowledge()end end,
   position=UDim2.new(0,0,1,-16),anchor=Vector2.new(0,1)})
  return e("ScreenGui",{Name="AnotherClientAccountModeration",DisplayOrder=2147483000,ResetOnSpawn=false,IgnoreGuiInset=true,ZIndexBehavior=Enum.ZIndexBehavior.Sibling},{
   Block=e("TextButton",{Name="AccountActionBlock",Text="",Modal=true,Active=true,Selectable=false,AutoButtonColor=false,BackgroundColor3=bg,BorderSizePixel=0,Size=UDim2.fromScale(1,1)}),
   Card=e("CanvasGroup",{Name="ModerationCard",ref=ref,AnchorPoint=Vector2.new(.5,.5),Position=UDim2.fromScale(.5,.5),Size=UDim2.new(1,-32,1,-32),BackgroundColor3=panel,BorderSizePixel=0,ClipsDescendants=true},{
    Corner=corner(20),Limit=e("UISizeConstraint",{MaxSize=Vector2.new(620,820)}),Border=e("UIStroke",{Color=fg,Transparency=.88,Thickness=1}),
    Content=e("ScrollingFrame",{Position=UDim2.fromOffset(26,if state.step==2 then 76 else 32),Size=UDim2.new(1,-52,1,-footerHeight-(if state.step==2 then 80 else 40)),
     BackgroundTransparency=1,BorderSizePixel=0,CanvasSize=UDim2.new(),AutomaticCanvasSize=Enum.AutomaticSize.Y,ScrollBarThickness=3,ScrollBarImageColor3=muted,ScrollingDirection=Enum.ScrollingDirection.Y},content),
    Footer=e("Frame",{Position=UDim2.new(0,26,1,-footerHeight),Size=UDim2.new(1,-52,0,footerHeight),BackgroundTransparency=1},footer),
    More=if state.step==1 then e("TextButton",{Name="AccountMenu",Text="",Position=UDim2.new(1,-64,0,28),Size=UDim2.fromOffset(36,36),BackgroundTransparency=1,
     [React.Event.Activated]=function()setMenu(not menu)end},{Icon=deps.icon("ThreeDotsVertical",22,fg,{Position=UDim2.fromOffset(7,7)})})else nil,
    Logout=if menu and state.step==1 then e(Action,{text=words.logout,bg=inset,fg=fg,onPress=api.logout,disabled=state.busy,position=UDim2.new(1,-26,0,66),anchor=Vector2.new(1,0),size=UDim2.fromOffset(160,42)})else nil,
    Back=if state.step==2 then e("TextButton",{Name="Back",Text="",Position=UDim2.fromOffset(18,20),Size=UDim2.fromOffset(40,40),BackgroundTransparency=1,
     [React.Event.Activated]=function()deps.sound("retroceder");api.page(1)end},{Icon=deps.icon("ArrowSmallLeft",24,fg,{Position=UDim2.fromOffset(8,8)})})else nil,
   }),
  })
 end
 return View
end
