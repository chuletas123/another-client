return function(deps)
 local React=deps.React;local e=React.createElement;local api=deps.api
 local function round(n)return e("UICorner",{CornerRadius=UDim.new(0,n)})end
 local function text(value,color,size,props)
  local p={Text=value,TextColor3=color,TextSize=size,Font=Enum.Font.BuilderSans,RichText=false,BackgroundTransparency=1,BorderSizePixel=0,TextWrapped=true,TextXAlignment=Enum.TextXAlignment.Left}
  for k,v in pairs(props or{})do p[k]=v end
  return e("TextLabel",p)
 end
 local function useState()
  local _,update=React.useState(api.revision)
  React.useEffect(function()local link=api.subscribe(function()update(api.revision)end);return function()link:Disconnect()end end,{})
  return api.state
 end
 local function button(name,icon,callback,bg,fg,order,disabled)
  return e("TextButton",{Name=name,Text="",Size=UDim2.new(1,0,0,48),BackgroundColor3=bg:Lerp(fg,.1),BackgroundTransparency=.13,BorderSizePixel=0,
   LayoutOrder=order,AutoButtonColor=not disabled,Active=not disabled,Selectable=not disabled,[React.Event.Activated]=function()if not disabled then callback()end end},{
   Corner=round(12),Icon=deps.icon(icon,22,fg,{Position=UDim2.fromOffset(15,13)}),
   Label=text(name,fg,16,{Position=UDim2.fromOffset(48,0),Size=UDim2.new(1,-60,1,0),TextTransparency=if disabled then .5 else 0}),
  })
 end
 local function Panel(props)
  local state=useState();local words=deps.words();local theme=deps.useStyle().Theme
  local bg=theme.BackgroundDefault.Color;local fg=theme.TextDefault.Color;local muted=(theme.TextMuted or theme.TextDefault).Color
  React.useEffect(function()if props.visible==false then return nil end;return api.watch()end,{props.visible})
  local busy=state.finishing or state.status=="starting"or state.status=="starting-video"or state.status=="screenshot"
  local function capture(action)
   if props.close then props.close()end
   -- Let the menu finish disappearing before the first captured frame.
   task.delay(.2,function()api.action(action)end)
  end
  if props.visible==false then return nil end
  return e("ScrollingFrame",{Name="AnotherClientCaptures",Size=UDim2.fromScale(1,1),BackgroundTransparency=1,BorderSizePixel=0,
   CanvasSize=UDim2.new(),AutomaticCanvasSize=Enum.AutomaticSize.Y,ScrollBarThickness=4,ScrollingDirection=Enum.ScrollingDirection.Y},{
   Pad=e("UIPadding",{PaddingLeft=UDim.new(0,12),PaddingRight=UDim.new(0,12),PaddingTop=UDim.new(0,12),PaddingBottom=UDim.new(0,16)}),
   Layout=e("UIListLayout",{SortOrder=Enum.SortOrder.LayoutOrder,Padding=UDim.new(0,10)}),
   Title=text(words.title,fg,24,{Size=UDim2.new(1,0,0,34),Font=Enum.Font.BuilderSansBold,LayoutOrder=1}),
   Help=text(words.help,muted,14,{Size=UDim2.new(1,0,0,44),LayoutOrder=2}),
   Screenshot=button(words.screenshot,"PhotoCamera",function()capture("screenshot")end,bg,fg,3,busy),
   Video=button(if state.recording then words.stop else words.video,if state.recording then "StopSmall"else "FrameRecord",function()capture(if state.recording then "stop-video"else "start-video")end,bg,fg,4,busy),
   Status=text(if state.error and state.error~=""then words.error elseif state.finishing then words.saving elseif state.recording then words.recording else words.ready,muted,14,{Size=UDim2.new(1,0,0,36),LayoutOrder=5}),
   Images=button(words.images,"Folder",function()api.action("open-images")end,bg,fg,6,false),
   Videos=button(words.videos,"VideoCamera",function()api.action("open-videos")end,bg,fg,7,false),
   Detail=text(words.audio.."\n"..words.limit,muted,13,{Size=UDim2.new(1,0,0,52),LayoutOrder=8}),
   Last=text(state.lastFile or"",muted,12,{Size=UDim2.new(1,0,0,40),LayoutOrder=9}),
  })
 end
 local rainbow=ColorSequence.new({
  ColorSequenceKeypoint.new(0,Color3.fromRGB(255,88,104)),
  ColorSequenceKeypoint.new(.17,Color3.fromRGB(255,185,73)),
  ColorSequenceKeypoint.new(.34,Color3.fromRGB(119,235,126)),
  ColorSequenceKeypoint.new(.5,Color3.fromRGB(71,210,242)),
  ColorSequenceKeypoint.new(.67,Color3.fromRGB(111,125,255)),
  ColorSequenceKeypoint.new(.84,Color3.fromRGB(226,107,245)),
  ColorSequenceKeypoint.new(1,Color3.fromRGB(255,88,104)),
 })
 local function RecordingOutline()
  local gradient=React.useRef(nil)
  React.useEffect(function()
   if not gradient.current then return nil end
   local input=game:GetService("UserInputService")
   local movement=game:GetService("TweenService"):Create(gradient.current,
    TweenInfo.new(5,Enum.EasingStyle.Linear,Enum.EasingDirection.InOut,-1),{Rotation=360})
   local focused=input.WindowFocused:Connect(function()movement:Play()end)
   local blurred=input.WindowFocusReleased:Connect(function()movement:Pause()end)
   movement:Play()
   return function()focused:Disconnect();blurred:Disconnect();movement:Cancel();movement:Destroy()end
  end,{})
  return e("Frame",{Name="RecordingOutline",Position=UDim2.fromOffset(2,2),Size=UDim2.new(1,-4,1,-4),
   BackgroundTransparency=1,BorderSizePixel=0,Active=false,Selectable=false},{
   Corner=round(8),Stroke=e("UIStroke",{Thickness=2,Transparency=.04,Color=Color3.new(1,1,1),
    ApplyStrokeMode=Enum.ApplyStrokeMode.Border},{Gradient=e("UIGradient",{ref=gradient,Color=rainbow,Rotation=0})}),
  })
 end
 local function Hud()
  local state=useState();local words=deps.words();local style=deps.useStyle().Theme
  local bg=style.BackgroundDefault.Color;local fg=style.TextDefault.Color
  local shown,setShown=React.useState(nil);local first=React.useRef(true)
  local images,videos=state.savedImages or 0,state.savedVideos or 0
  React.useEffect(function()
   if first.current then first.current=false;return nil end
   if images+videos==0 then return nil end
   setShown(words.saved..": "..(state.lastFile or""))
   local timer=task.delay(3,function()setShown(nil)end)
   return function()pcall(task.cancel,timer)end
  end,{images,videos})
  React.useEffect(function()
   if not state.error or state.error==""then return nil end
   setShown(words.error)
   local timer=task.delay(3,function()setShown(nil)end)
   return function()pcall(task.cancel,timer)end
  end,{state.error})
  local recording=state.recording or state.finishing
  if not recording and not shown then return nil end
  return e("ScreenGui",{Name="AnotherClientCaptureIndicator",DisplayOrder=945,ResetOnSpawn=false,IgnoreGuiInset=true,ZIndexBehavior=Enum.ZIndexBehavior.Sibling},{
   Outline=if recording then e(RecordingOutline)else nil,
   Notice=if shown and not recording then text(shown,fg,14,{Name="CaptureSaved",AnchorPoint=Vector2.new(.5,0),Position=UDim2.new(.5,0,0,20),Size=UDim2.new(.8,0,0,48),BackgroundColor3=bg,BackgroundTransparency=.08})else nil,
  })
 end
 local function HomeDock()
  local open,setOpen=React.useState(false);local words=deps.words();local theme=deps.useStyle().Theme
  local bg=theme.BackgroundDefault.Color;local fg=theme.TextDefault.Color
  return deps.portal(e("ScreenGui",{Name="AnotherClientHomeCaptures",DisplayOrder=930,ResetOnSpawn=false,IgnoreGuiInset=false,ZIndexBehavior=Enum.ZIndexBehavior.Sibling},{
   Open=e("TextButton",{Name="Captures",Text="",AnchorPoint=Vector2.new(0,1),Position=UDim2.new(0,16,1,-18),Size=UDim2.fromOffset(44,44),BackgroundColor3=bg:Lerp(fg,.12),BackgroundTransparency=.1,BorderSizePixel=0,[React.Event.Activated]=function()setOpen(not open)end},{Corner=round(14),Icon=deps.icon("PhotoCamera",22,fg,{AnchorPoint=Vector2.new(.5,.5),Position=UDim2.fromScale(.5,.5)})}),
   Dialog=if open then e("Frame",{AnchorPoint=Vector2.new(.5,.5),Position=UDim2.fromScale(.5,.5),Size=UDim2.new(.86,0,.78,0),BackgroundColor3=bg,BackgroundTransparency=.04,BorderSizePixel=0},{
    Corner=round(18),Limit=e("UISizeConstraint",{MaxSize=Vector2.new(520,560)}),
    Content=e("Frame",{Position=UDim2.fromOffset(8,40),Size=UDim2.new(1,-16,1,-48),BackgroundTransparency=1},{Panel=e(Panel,{visible=true,close=function()setOpen(false)end})}),
    Close=e("TextButton",{Text="",AnchorPoint=Vector2.new(1,0),Position=UDim2.new(1,-10,0,6),Size=UDim2.fromOffset(32,32),BackgroundTransparency=1,[React.Event.Activated]=function()setOpen(false)end},{Icon=deps.icon("X",20,fg,{Position=UDim2.fromOffset(6,6)})}),
   })else nil,
  }))
 end
 return {Panel=Panel,Home=HomeDock,Hud=Hud}
end
