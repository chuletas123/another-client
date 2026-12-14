-- Install around BOTH native managers, passing isInExperience in deps.
-- Native Party/voice/invitation event receivers retain their original tree.
return function(NativeManager,deps)
 local React=deps.React
 local e=React.createElement
 local api=deps.getRuntime()
 return function(props)
  local dispatch=deps.useDispatch()
  local account=deps.useSelector(function(state)
   return tonumber(state.LocalUserId)or deps.localPlayerId()
  end)
  React.useEffect(function()
   api.start(if account and account>0 then account else nil)
  end,{account})
  React.useEffect(function()
   if not account or account<=0 then return nil end
   local link=api.bindNativeOpen(function(conversationId)
    if type(conversationId)~="string"or conversationId==""then return false end
    if deps.isInExperience then
     if type(props.navigateToChat)~="function"then return false end
     props.navigateToChat(conversationId)
    else
     dispatch(deps.nativeNavigateIntoChat({conversationId=conversationId},true))
    end
    return true
   end)
   return function()link:Disconnect()end
  end,{account,props.navigateToChat,dispatch})
  local children={NativeManager=e(NativeManager,props)}
  if account and account>0 and deps.NotificationView then
   children.Notifications=e(deps.NotificationView,{api=api,account=account,isInExperience=deps.isInExperience})
  end
  return e(React.Fragment,nil,children)
 end
end
