-- Wrap the native ChatConversation component, not its providers or message list.
return function(NativeConversation,deps,createHelpers)
 local React=deps.React
 local e=React.createElement
 local api=deps.getRuntime()
 local ui=createHelpers(deps)
 return function(props)
  ui.useRevision()
  local words=deps.words()
  local colors=ui.colors(deps.useStyle())
  local frame=React.useRef(nil)
  local id=if props.conversationId then tostring(props.conversationId)else ""
  local visible=props.chatIsVisible~=false and props.isVisible~=false
  local row=api.getConversation(id)
  local gate=row and api.available and row.canSend==false and
   (row.requestStatus=="pending"or row.requestStatus=="draft")
  local incoming=gate and row.isRequestIncoming==true
  React.useEffect(function()
   if id==""then return nil end
   local cleanup=api.setActive(id,visible)
   if api.available and not row then api.loadConversation(id)end
   return function()if type(cleanup)=="function"then cleanup()end end
  end,{id,api.available,visible})
  ui.useFade(frame,if gate then id..":"..tostring(incoming)else "")
  if not gate then return e(NativeConversation,props)end
  local nativeProps=table.clone(props)
  nativeProps.shouldDisableChatInputBar=true
  nativeProps.shouldShowChatInputBar=false
  -- Never activate the native disabled-input link or allow delayed typing calls.
  nativeProps.postTypingStatus=function()end
  nativeProps.onDisabledInputBarActivated=function()end
  local prompt=if incoming then string.gsub(words.acceptPrompt or "", "{name}",function()return ui.name(row)end)
   else words.requestSent
  local actionChildren={Layout=e("UIListLayout",{FillDirection=Enum.FillDirection.Horizontal,
   SortOrder=Enum.SortOrder.LayoutOrder,Padding=UDim.new(0,8)})}
  if incoming then
   actionChildren.Accept=ui.button(words.accept,function()api.accept(id)end,colors,{Name="AcceptMessageRequest",disabled=row.canAccept~=true,LayoutOrder=1,Size=UDim2.new(.5,-4,1,0),BackgroundColor3=colors.accent,BackgroundTransparency=.15})
   actionChildren.Reject=ui.button(words.reject,function()api.reject(id)end,colors,{Name="RejectMessageRequest",LayoutOrder=2,Size=UDim2.new(.5,-4,1,0)})
  end
  return e("Frame",{Name="AnotherClientRequestConversation",Size=UDim2.fromScale(1,1),
   BackgroundTransparency=1,BorderSizePixel=0,ClipsDescendants=true},{
   Native=e("Frame",{Size=UDim2.new(1,0,1,if incoming then -132 else -78),BackgroundTransparency=1,BorderSizePixel=0},{Conversation=e(NativeConversation,nativeProps)}),
   Gate=e("CanvasGroup",{Name="MessageRequestComposerGate",ref=frame,GroupTransparency=0,
    Size=UDim2.new(1,0,0,if incoming then 132 else 78),Position=UDim2.fromScale(0,1),AnchorPoint=Vector2.new(0,1),
    BackgroundColor3=colors.surface,BackgroundTransparency=.04,BorderSizePixel=0,ZIndex=10,Active=true},{
    Corner=ui.corner(14),
    Prompt=ui.label(prompt,colors.text,14,{TextWrapped=true,TextTruncate=Enum.TextTruncate.None,
     Position=UDim2.fromOffset(14,10),Size=UDim2.new(1,-28,0,54)}),
    Actions=if incoming then e("Frame",{Size=UDim2.new(1,-28,0,38),Position=UDim2.new(0,14,1,-50),BackgroundTransparency=1,BorderSizePixel=0},actionChildren)else nil,
   }),
  })
 end
end
