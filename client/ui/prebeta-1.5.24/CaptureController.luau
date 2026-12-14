-- State and transport are independent of rendering; idle captures do not poll.
return function(env)
 local api={state={status="ready",recording=false,finishing=false,savedImages=0,savedVideos=0},revision=0}
 local listeners,watchers={},0
 local timer,inFlight,closed=nil,false,false
 local function emit()api.revision+=1;for fn in pairs(listeners)do pcall(fn)end end
 local pump
 local function schedule()
  if closed or timer or not(watchers>0 or api.state.recording or api.state.finishing or api.state.status=="starting"or api.state.status=="starting-video"or api.state.status=="screenshot")then return end
  timer=env.delay(.5,function()timer=nil;pump("status")end)
 end
 pump=function(action,silent)
  if closed then return false end
  if action=="status"and inFlight then return false end
  if action=="status"then inFlight=true end
  local payload={action=action}
  if action~="status"then payload.id=env.id()end
  local finished=false
  env.request(payload,function(ok,result)
   if finished or closed then return end;finished=true
   if action=="status"then inFlight=false end
   if silent and (not ok or type(result)~="table"or result.ok==false)then schedule();return end
   if ok and type(result)=="table"and type(result.status)=="string"then
    api.state=result
   else
    api.state=table.clone(api.state);api.state.error="capture-failed"
    -- A failed status response cannot spin forever after the owner disappears.
    if action=="status"then api.state.recording=false;api.state.finishing=false;api.state.status="unavailable"end
   end
   emit();schedule()
  end)
  return true
 end
 function api.subscribe(fn)
  listeners[fn]=true
  return {Disconnect=function()listeners[fn]=nil end}
 end
 function api.watch()
  if closed then return function()end end
  watchers+=1;pump("status")
  local released=false
  return function()if released then return end;released=true;watchers=math.max(0,watchers-1)end
 end
 function api.refresh()return pump("status",true)end
 function api.action(action)
  if closed then return false end
  if action~="screenshot"and action~="start-video"and action~="stop-video"and action~="open-images"and action~="open-videos"then return false end
  -- Reserve the state immediately so a double key cannot start a second encoder.
  if action=="start-video"and(api.state.recording or api.state.finishing or api.state.status=="starting"or api.state.status=="starting-video")then return false end
  if action=="start-video"or action=="screenshot"then api.state=table.clone(api.state);api.state.status=if action=="start-video"then "starting"else "screenshot";emit()end
  return pump(action)
 end
 function api.toggleVideo()return api.action(if api.state.recording or api.state.status=="starting"or api.state.status=="starting-video"then "stop-video"else "start-video")end
 function api.close()
  closed=true;if timer then env.cancel(timer);timer=nil end
  table.clear(listeners)
 end
 return api
end
