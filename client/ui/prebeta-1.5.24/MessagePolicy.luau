return function()
 local policy={}
 function policy.userId(value)
  local n=tonumber(value)
  return if n and n>=1 and n<=9007199254740991 and n%1==0 then n else nil
 end
 function policy.key(value)
  if type(value)~="string"and type(value)~="number"then return nil end
  local s=tostring(value)
  return if #s<=64 and string.match(s,"^[1-9]%d*$")then s else nil
 end
 function policy.cursor(value)
  return if type(value)=="string"and #value<=96 and string.match(value,"^[%w_-]+$")then value else nil
 end
 function policy.text(value,limit)
  if type(value)~="string"or #value>16384 or not utf8.len(value)then return ""end
  value=string.gsub(value,"%c"," ")
  local n=utf8.len(value)
  if n>limit then value=string.sub(value,1,utf8.offset(value,limit+1)-1).."..."end
  return value
 end
 function policy.conversation(row,account)
  if type(row)~="table"or not policy.key(row.id)or type(row.participants)~="table"or #row.participants~=2 then return nil end
  local own,other=nil,nil
  for _,person in ipairs(row.participants)do
   if type(person)~="table"or not policy.userId(person.id)then return nil end
   if tonumber(person.id)==account then own=person else other=person end
  end
  if not own or not other or tonumber(other.id)==account then return nil end
  local result=table.clone(row)
  result.id=policy.key(row.id);result.otherUserId=tonumber(other.id)
  result.otherUser={id=result.otherUserId,name=policy.text(other.name,64),displayName=policy.text(other.displayName,64)}
  result.canSend=row.canSend==true;result.canAccept=row.canAccept==true
  result.isRequestIncoming=row.isRequestIncoming==true
  result.requestStatus=if row.requestStatus=="pending"or row.requestStatus=="draft"then row.requestStatus else "accepted"
  return result
 end
 function policy.event(row,account)
  if type(row)~="table"or not policy.key(row.id)or not policy.key(row.conversationId)then return nil end
  if not({Message=true,MessageRequest=true,ConversationChanged=true,RequestAccepted=true,ConversationRemoved=true})[row.type]then return nil end
  local result={id=policy.key(row.id),conversationId=policy.key(row.conversationId),type=row.type}
  if row.type=="Message"or row.type=="MessageRequest"then
   if type(row.actor)~="table"then return nil end
   local sender=policy.userId(row.actor.id)
   if not sender or sender==account then return nil end
   result.actor={id=sender,name=policy.text(row.actor.name,64),displayName=policy.text(row.actor.displayName,64)}
   result.preview=policy.text(row.preview,160)
  end
  return result
 end
 return policy
end
