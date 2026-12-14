-- The clock interpolates display only. Eligibility and unlocking always come
-- from an authenticated, current server response, including after a deadline.
return function(env)
 local api={state={locked=false,step=1,agree=false,available=false,busy=false,phase="in"},revision=0}
 local listeners={};local stopped=false;local generation=0;local timer=nil;local busy=false;local account=nil
 local receivedAt,remainingAt,lastEligible=0,0,-100
 local function emit()api.revision+=1;for fn in pairs(listeners)do fn()end end
 function api.subscribe(fn)listeners[fn]=true;return {Disconnect=function()listeners[fn]=nil end}end
 function api.remaining()return math.max(0,math.ceil(remainingAt-(env.clock()-receivedAt)))end
 function api.canAccept()
  local s=api.state;return s.locked and s.notice~=nil and s.step==2 and s.agree and s.available and not s.busy
   and s.notice.kind~="permanent"and s.notice.canReactivate==true and env.clock()-lastEligible<10
 end
 local function accept(value)
  local s=api.state
  if type(value)~="table"or value.ok~=true or value.available~=true then s.available=false;emit();return false end
  if value.authenticated==false then
   s.locked=false;s.notice=nil;s.agree=false;s.available=true;emit();return true
  end
  local doc=value.snapshot
  if value.authenticated~=true or type(doc)~="table"then s.available=false;emit();return false end
  if doc.moderation==nil then s.locked=false;s.notice=nil;s.agree=false;s.available=true;emit();return true end
  local n=doc.moderation
  if type(n)~="table"or not tonumber(n.id)or(n.kind~="warning"and n.kind~="suspended"and n.kind~="permanent")then s.locked=true;s.available=false;emit();return false end
  if not s.notice or n.id~=s.notice.id then s.step=1;s.agree=false;s.expanded=false;s.phase="in"end
  if n.kind=="permanent"then n.canReactivate=false end
  s.notice=n;s.userId=doc.punishedUserId;s.locked=true;s.available=true
  receivedAt=env.clock()
  local server=env.date(doc.serverNow);local expiry=env.date(n.expiresAt)
  s.remainingKnown=server~=nil and expiry~=nil
  remainingAt=if server and expiry then math.max(0,(expiry-server)/1000)else 0
  lastEligible=if n.canReactivate==true then receivedAt else -100
  emit();return true
 end
 local function send(payload,done)
  if busy or stopped then return end;busy=true;api.state.busy=true;emit()
  local token=generation
  env.request(payload,function(ok,value)
   if stopped or token~=generation then return end
   busy=false;api.state.busy=false
   if ok then accept(value)else api.state.available=false;emit()end
   if done then done()end
  end)
 end
 function api.refresh()send({action="status"})end
 function api.setAccount(id)
  if id==account then return end;account=id;generation+=1;busy=false
  api.state={locked=id~=nil,step=1,agree=false,available=false,busy=false,phase="in"}
  emit();api.refresh()
 end
 function api.setAgreement(value)api.state.agree=value==true and api.state.available;emit()end
 function api.page(step)
  if api.state.phase=="out"or(step~=1 and step~=2)then return end
  api.state.phase="out";emit();local token=generation
  env.delay(.13,function()if stopped or token~=generation then return end;api.state.step=step;api.state.phase="in";emit()end)
 end
 function api.expand()api.state.expanded=not api.state.expanded;emit()end
 function api.acknowledge()
  if not api.canAccept()then return end
  send({action="acknowledge",punishmentId=api.state.notice.id,isAgreed=true},function()api.state.agree=false;emit()end)
 end
 function api.logout()
  if busy then return end
  if env.nativeLogout and env.nativeLogout()then return end
  send({action="logout"},function()if not api.state.locked and env.loggedOut then env.loggedOut()end end)
 end
 local function poll()
  if stopped then return end
  timer=env.delay(if api.state.locked then 2 else 10,function()api.refresh();poll()end)
 end
 function api.start()api.refresh();poll()end
 function api.close()stopped=true;generation+=1;if timer then env.cancel(timer)end;listeners={}end
 return api
end
