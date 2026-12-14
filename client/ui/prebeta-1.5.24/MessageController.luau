-- One authenticated, process-local observer per data model. No frame polling.
return function(env,policy)
 local api={account=nil,available=false,revision=0,requests={},conversations={},notices={},selectedTab="chats",error=nil}
 local subscribers,rows,seen,openers={},{},{},{}
 local seenOrder={}
 local epoch,openerId,activeId,activeSerial,openSerial=0,0,nil,0,0
 local timer,realtime,cursor,busy,refreshing,pendingOpen=nil,nil,nil,false,false,nil
 local function emit()
  api.revision+=1
  for fn in pairs(subscribers)do pcall(fn)end
 end
 function api.subscribe(fn)
  subscribers[fn]=true
  return {Disconnect=function()subscribers[fn]=nil end}
 end
 local function current(token,account)return epoch==token and api.account==account end
 local function failure()api.error="requestError";emit()end
 local function request(method,path,payload)return env.request(method,path,payload)end
 local function update(row)
  local result=policy.conversation(row,api.account)
  if result then rows[result.id]=result end
  return result
 end
 local function lists(token,account)
  local ok,chats=pcall(request,"GET","conversations")
  if not current(token,account)then return end
  local reqOk,requests=pcall(request,"GET","message-requests")
  if not current(token,account)then return end
  if ok and reqOk and type(chats)=="table"and type(chats.conversations)=="table"and type(requests)=="table"and type(requests.conversations)=="table"then
   local newRows,newChats,newRequests={},{},{}
   for _,item in ipairs(chats.conversations)do
    if #newChats>=100 then break end
    local row=policy.conversation(item,account)
    if row then newRows[row.id]=row;table.insert(newChats,row)end
   end
   for _,item in ipairs(requests.conversations)do
    if #newRequests>=100 then break end
    local row=policy.conversation(item,account)
    if row and row.isRequestIncoming and row.requestStatus=="pending"then newRows[row.id]=row;table.insert(newRequests,row)end
   end
   rows=newRows;api.conversations=newChats;api.requests=newRequests;emit()
  end
 end
 function api.refresh()
  if not api.account or refreshing then return end
  refreshing=true;local token,account=epoch,api.account
  env.spawn(function()
   pcall(lists,token,account)
   if current(token,account)then refreshing=false end
  end)
 end
 local loading={}
 function api.loadConversation(id)
  id=policy.key(id)
  if not id or not api.account or loading[id]then return end
  loading[id]=true;local token,account=epoch,api.account
  env.spawn(function()
   local ok,row=pcall(request,"GET","conversations/"..id)
   if not current(token,account)then return end
   loading[id]=nil
   if ok and update(row)then emit()end
  end)
 end
 function api.getConversation(id)return rows[policy.key(id)or""]end
 function api.setTab(tab)
  api.selectedTab=if tab=="requests"then "requests"else "chats"
  api.error=nil;api.refresh();emit()
 end
 function api.setActive(id,visible)
  activeSerial+=1;local serial=activeSerial
  activeId=if visible then policy.key(id)else nil
  return function()if activeSerial==serial then activeId=nil end end
 end
 function api.dismiss(id)
  for i,row in ipairs(api.notices)do if row.id==id then table.remove(api.notices,i);emit();break end end
 end
 local function navigate()
  if not pendingOpen then return end
  local newest=nil
  for id,callback in pairs(openers)do if not newest or id>newest then newest=id end end
  if newest then
   local target=pendingOpen
   local ok,result=pcall(openers[newest],target.id,target.userId,target.incoming)
   if ok and result~=false and pendingOpen==target then pendingOpen=nil end
  end
 end
 function api.bindNativeOpen(callback)
  openerId+=1;local id=openerId;openers[id]=callback
  env.defer(navigate)
  return {Disconnect=function()openers[id]=nil end}
 end
 function api.open(userId,conversationId,incoming)
  userId=policy.userId(userId);conversationId=policy.key(conversationId)
  if not api.account or userId==api.account or(not userId and not conversationId)then return end
  openSerial+=1;local intent=openSerial
  local token,account=epoch,api.account
  env.spawn(function()
   local row=conversationId and rows[conversationId]or nil
   if not row then
    local ok,result
    if conversationId then ok,result=pcall(request,"GET","conversations/"..conversationId)
    else ok,result=pcall(request,"POST","conversations",{userId=userId})end
    if not current(token,account)or intent~=openSerial then return end
    if not ok then failure();return end
    row=update(result)
   end
   if not current(token,account)or intent~=openSerial or not row then return end
   api.error=nil;api.selectedTab=if row.isRequestIncoming then "requests"else "chats"
   pendingOpen={id=row.id,userId=row.otherUserId,incoming=row.isRequestIncoming}
   emit();navigate();api.refresh()
  end)
 end
 function api.navigateRequest(id)return api.open(nil,id,true)end
 local changing={}
 local function decide(id,action)
  id=policy.key(id)
  if not id or not api.account or changing[id]then return end
  local row=rows[id]
  if not row or not row.isRequestIncoming or(action=="accept"and not row.canAccept)then return end
  changing[id]=true;local token,account,intent=epoch,api.account,openSerial
  env.spawn(function()
   local ok,result=pcall(request,"POST","message-requests/"..id.."/"..action,{})
   if not current(token,account)then return end
   changing[id]=nil
   if not ok then failure();return end
   api.error=nil
   if action=="accept"then
    if not update(result)then
     local loaded,details=pcall(request,"GET","conversations/"..id)
     if not current(token,account)then return end
     if loaded then update(details)end
    end
    if intent==openSerial then
     api.selectedTab="chats";pendingOpen={id=id,userId=row.otherUserId,incoming=false};navigate()
    end
   else
    rows[id]=nil
    for i=#api.notices,1,-1 do if api.notices[i].conversationId==id then table.remove(api.notices,i)end end
   end
   emit();api.refresh()
  end)
 end
 function api.accept(id)decide(id,"accept")end
 function api.reject(id)decide(id,"reject")end
 local function poll(token,account)
  if not current(token,account)then return end
  if busy then return end
  busy=true
  env.spawn(function()
   local ok,result=pcall(request,"GET","message-events"..(cursor and("?cursor="..cursor)or""))
   if not current(token,account)then return end
   local changed=false
   if ok and type(result)=="table"and result.schemaVersion==1 and type(result.events)=="table"and policy.cursor(result.cursor)then
    changed=not api.available or result.reset==true;api.available=true
    for i,item in ipairs(result.events)do
     if i>200 then break end
     local event=policy.event(item,account)
     if event and not seen[event.id]then
      seen[event.id]=true;table.insert(seenOrder,event.id);changed=true
      if #seenOrder>512 then seen[table.remove(seenOrder,1)]=nil end
      if event.type=="ConversationRemoved"then
       rows[event.conversationId]=nil
       for n=#api.notices,1,-1 do if api.notices[n].conversationId==event.conversationId then table.remove(api.notices,n)end end
      elseif event.actor and not result.reset and event.conversationId~=activeId then
       table.insert(api.notices,event)
       while #api.notices>3 do table.remove(api.notices,1)end
      end
     end
    end
    if cursor~=result.cursor then cursor=result.cursor;pcall(env.saveCursor,account,cursor)end
    if changed then emit();api.refresh()end
   end
   busy=false
   local delay=if ok and type(result)=="table"and result.hasMore==true then .1 elseif api.available then 3 else 30
   timer=env.delay(delay,function()poll(token,account)end)
  end)
 end
 function api.wake()
  if not api.account then return end
  if timer then env.cancel(timer);timer=nil end
  poll(epoch,api.account)
 end
 function api.start(id)
  id=policy.userId(id)
  if id==api.account then return end
  epoch+=1
  openSerial+=1
  if timer then env.cancel(timer);timer=nil end
  if realtime then pcall(function()realtime:Disconnect()end);realtime=nil end
  api.account=id;api.available=false;api.error=nil;api.requests={};api.conversations={};api.notices={};api.selectedTab="chats"
  rows={};seen={};seenOrder={};loading={};changing={};activeId=nil;pendingOpen=nil;busy=false;refreshing=false;cursor=nil
  emit()
  if not id then return end
  local ok,saved=pcall(env.loadCursor,id)
  if ok then cursor=policy.cursor(saved)end
  local token=epoch
  local connected,link=pcall(env.connectRealtime,function()if current(token,id)then api.wake()end end)
  if connected then realtime=link end
  poll(token,id)
 end
 return api
end
