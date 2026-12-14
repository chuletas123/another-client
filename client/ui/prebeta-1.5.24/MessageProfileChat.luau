return function(NativeHook,deps)
 local React=deps.React
 local api=deps.getRuntime()
 local profile=script:FindFirstAncestor("ProfilePlatform")
 local useJson=require(profile.Hooks.useProfileJsonComponent)
 local actionsKind=require(profile.Common.Enums).Components.Actions
 return function(profileId)
  local native,contextual=NativeHook(profileId)
  local json=useJson(actionsKind)or{}
  local words=deps.words()
  local _,update=React.useState(api.revision)
  React.useEffect(function()local link=api.subscribe(function()update(api.revision)end);return function()link:Disconnect()end end,{})
  local target=tonumber(profileId)
  local status=json.friendStatus
  if not target or target==api.account or type(native)~="table"or type(native.primary)~="table"
   or not({friend=true,nonfriend=true,requestSent=true,requestReceived=true})[status]then return native,contextual end
  local blocked=false
  for _,action in ipairs(json.buttons or{})do if action.type=="Unblock"then blocked=true end end
  if blocked or not native.primary[1]then return native,contextual end
  local result=table.clone(native);result.primary=table.clone(native.primary)
  local chat=table.clone(native.primary[1])
  if status=="friend"and chat.isDisabled then return native,contextual end
  chat.isDisabled=false;chat.disabledReason=nil;chat.text=words.chat
  chat.onActivated=function()api.sound("action");api.open(target)end
  result.primary[1]=chat
  return result,contextual
 end
end
