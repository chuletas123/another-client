-- One voice. Store/device events only; no polling or frame callbacks.
return function(createPlayer)
 local player,owner=nil,nil
 local playing,closed=false,false
 local controller={}
 function controller.update(context)
  if closed then return end
  if context.account~=owner then
   if player then player.destroy();player=nil end
   playing=false;owner=context.account
  end
  local active=owner~=nil and context.allowed and context.inApp and context.focused and not context.joining
  if active then
   if not player then player=createPlayer()end
   if not playing then player.play();playing=true end
  elseif playing then
   player.pause();playing=false
  end
 end
 function controller.destroy()
  if closed then return end
  closed=true;playing=false
  if player then player.destroy();player=nil end
 end
 return controller
end
