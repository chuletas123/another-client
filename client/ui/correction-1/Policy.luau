return function(now,schedule,emit)
 local policy={}
 local enabled,focused=false,true
 local scopes={}
 local lastKind,lastAt=nil,-100
 local intentAt=-100
 local priorities={action=1,page=2,retroceder=3,pagegame=4}
 function policy.setEnabled(value)enabled=value==true end
 function policy.setFocused(value)focused=value==true end
 local function play(kind,isIntent)
  if not enabled or not focused or not priorities[kind]then return end
  local time=now()
  -- Only collapse nested callbacks from the same click. Distinct fast clicks
  -- are not queued behind a debounce or behind completion of a page animation.
  if kind==lastKind and time-lastAt<.018 then return end
  if kind=="action"and lastKind and priorities[lastKind]>1 and time-lastAt<.035 then return end
  if kind=="page"and lastKind=="retroceder"and time-lastAt<.08 then return end
  if isIntent and kind~="action"then intentAt=time end
  lastKind=kind;lastAt=time
  emit(kind)
 end
 function policy.event(kind)play(kind,true)end
 function policy.intent(kind)play(kind,true)end
 function policy.prime(scope,key)if key~=nil and not scopes[scope]then scopes[scope]={key}end end
 function policy.forget(scope)scopes[scope]=nil end
 local function navigate(scope,key,kind,back,commit)
  if key==nil then return end
  local history=scopes[scope]
  if not history then
   scopes[scope]={key}
   if kind=="pagegame"and (not commit or now()-intentAt>1.5)then play(kind,not commit)end
   return
  end
  if history[#history]==key then return end
  local found=nil
  for index=#history,1,-1 do if history[index]==key then found=index;break end end
  local backwards=if back~=nil then back else found~=nil
  if found then for index=#history,found+1,-1 do table.remove(history,index)end
  else table.insert(history,key);if #history>24 then table.remove(history,1)end end
  -- A view mounting after a click is confirmation of the same navigation.
  -- It must never replay that click's sound after a fade or a network fetch.
  if commit and now()-intentAt<=1.5 then return end
  play(if kind=="pagegame"then "pagegame"elseif backwards then "retroceder"else kind or "page",not commit)
 end
 function policy.navigate(scope,key,kind,back)navigate(scope,key,kind,back,false)end
 function policy.commitNavigate(scope,key,kind,back)navigate(scope,key,kind,back,true)end
 return policy
end
