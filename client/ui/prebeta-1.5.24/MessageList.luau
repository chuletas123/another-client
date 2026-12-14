-- Add a small Requests tab to the native Party list in Home and in experience.
return function(NativeList,deps,createHelpers)
 local React=deps.React
 local e=React.createElement
 local api=deps.getRuntime()
 local ui=createHelpers(deps)
 return function(props)
  ui.useRevision()
  local words=deps.words()
  local colors=ui.colors(deps.useStyle())
  local content=React.useRef(nil)
  local selected=api.selectedTab=="requests"
  ui.useFade(content,selected)
  React.useEffect(function()api.refresh();api.wake() end,{api.available})
  
  local ids={}
  local rows={}
  for _,row in ipairs(api.requests or {})do
   if row.isRequestIncoming==true and row.requestStatus=="pending"then
    ids[tostring(row.id)]=true
    table.insert(rows,row)
   end
  end
  local nativeProps=table.clone(props)
  nativeProps.itemList={}
  for _,item in ipairs(props.itemList or {})do
   if not ids[tostring(item.id)]then table.insert(nativeProps.itemList,item)end
  end
  local function tab(which,text,order)
   local active=(which=="requests")==selected
   local kids={Corner=ui.corner(10),Text=ui.label(text,if active then colors.text else colors.muted,13,
    {Position=UDim2.fromOffset(31,0),Size=UDim2.new(1,-36,1,0)})}
   if deps.icon then kids.Icon=deps.icon(which,16,if active then colors.text else colors.muted,
    {Position=UDim2.new(0,10,.5,-8)})end
   return e("TextButton",{Name="MessageTab_"..which,Text="",AutoButtonColor=false,BorderSizePixel=0,
    BackgroundColor3=colors.soft,BackgroundTransparency=if active then .15 else 1,
    Size=UDim2.new(.5,-4,1,0),LayoutOrder=order,
    [React.Event.Activated]=function()
     if api.sound then api.sound("page")end
     api.setTab(which);if which=="requests"then api.wake()end
    end},kids)
  end
  local requestChildren={Layout=e("UIListLayout",{SortOrder=Enum.SortOrder.LayoutOrder,Padding=UDim.new(0,6)}),
   Padding=e("UIPadding",{PaddingTop=UDim.new(0,8),PaddingBottom=UDim.new(0,8),PaddingLeft=UDim.new(0,6),PaddingRight=UDim.new(0,6)})}
  for index,row in ipairs(rows)do
   local who=ui.other(row)
   local userId=tonumber(row.otherUserId or who.id or who.userId)
   local id=tostring(row.id)
   requestChildren["Request_"..id]=e("TextButton",{Name="MessageRequestRow",LayoutOrder=index,Text="",AutoButtonColor=false,
    BackgroundColor3=colors.soft,BackgroundTransparency=.38,BorderSizePixel=0,Size=UDim2.new(1,-12,0,66),
    [React.Event.Activated]=function()api.open(userId,id,true)end},{
    Corner=ui.corner(13),
    Avatar=e("ImageLabel",{Image=if userId then "rbxthumb://type=AvatarHeadShot&id="..tostring(userId).."&w=150&h=150"else "",
     Position=UDim2.fromOffset(9,10),Size=UDim2.fromOffset(44,44),BackgroundTransparency=1,BorderSizePixel=0,
     ScaleType=Enum.ScaleType.Crop},{Corner=ui.corner(22)}),
    User=ui.label(ui.name(row),colors.text,14,{Position=UDim2.fromOffset(63,9),Size=UDim2.new(1,-73,0,24),Font=Enum.Font.BuilderSansBold}),
    Preview=ui.label(words.requestPending,colors.muted,12,{Position=UDim2.fromOffset(63,33),Size=UDim2.new(1,-73,0,23)}),
   })
  end
  if #rows==0 then requestChildren.Empty=ui.label(if api.available then words.noRequests else words.requestError,colors.muted,14,
   {TextWrapped=true,TextTruncate=Enum.TextTruncate.None,Size=UDim2.new(1,-12,0,84),TextXAlignment=Enum.TextXAlignment.Center})end
  return e("Frame",{Name="AnotherClientMessageRequests",Size=props.Size or UDim2.fromScale(1,1),
   Position=props.Position,LayoutOrder=props.LayoutOrder,BackgroundTransparency=1,BorderSizePixel=0},{
   Tabs=e("Frame",{Size=UDim2.new(1,-12,0,36),Position=UDim2.fromOffset(6,0),BackgroundTransparency=1,BorderSizePixel=0},{
    Layout=e("UIListLayout",{FillDirection=Enum.FillDirection.Horizontal,SortOrder=Enum.SortOrder.LayoutOrder,Padding=UDim.new(0,8)}),
    Chats=tab("chats",words.chats,1),Requests=tab("requests",words.requests,2)}),
   Content=e("CanvasGroup",{ref=content,GroupTransparency=0,Size=UDim2.new(1,0,1,-44),Position=UDim2.fromOffset(0,44),
    BackgroundTransparency=1,BorderSizePixel=0,ClipsDescendants=true},{
    Native=if not selected then e(NativeList,nativeProps)else nil,
    Requests=if selected then e("ScrollingFrame",{Name="IncomingMessageRequests",BackgroundTransparency=1,BorderSizePixel=0,
     Size=UDim2.fromScale(1,1),ScrollingDirection=Enum.ScrollingDirection.Y,CanvasSize=UDim2.new(),
     AutomaticCanvasSize=Enum.AutomaticSize.Y,ScrollBarThickness=3,ScrollBarImageColor3=colors.muted},requestChildren)else nil,
   }),
  })
 end
end
