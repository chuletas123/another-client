-- The launcher initializes the Windows UI language once, before native UI.
-- Follow later native language changes instead of forcing Windows on each boot.
return function(registry,localization)
 local storage=registry._acAppStorage
 local locale=storage:GetItem("AcPreferredLocaleV1")
 if locale~=""then
  local ok=pcall(function()localization:SetRobloxLocaleId(locale)end)
  if not ok then warn("[ACLocale] initial language could not be applied")end
 end
 local link=localization:GetPropertyChangedSignal("RobloxLocaleId"):Connect(function()
  if game.PlaceId~=0 then return end
  local selected=localization.RobloxLocaleId
  if type(selected)~="string"or selected==""then return end
  storage:SetItem("AcPreferredLocaleV1",selected)
  storage:SetItem("RobloxLocaleId",selected)
  storage:Flush()
 end)
 registry._acDeviceLocaleV1={link=link}
 return registry
end
