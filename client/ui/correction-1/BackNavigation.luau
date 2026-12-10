-- Sound at the actual native back dispatch, after its navigation-lock guard.
return function(original)
 local result=table.clone(original)
 result.new=function(name,callback)
  if name~="NavigateBack"then return original.new(name,callback)end
  return original.new(name,function(store,dispatch,...)
   return callback(store,function(action,...)
    local registry=require(game:GetService("CorePackages").Workspace.Packages.LocalStorage)
    local audio=registry._acUiAudioV1
    if audio and audio.intent and game.PlaceId==0 then audio.intent("retroceder")end
    return dispatch(action,...)
   end,...)
  end)
 end
 return result
end
