-- Keep the device language in both login and authenticated UI when the service
-- returns its default English locale. In-experience translation is unchanged.
return function(original,storage)
 return function(...)
  return original(...):andThen(function(result)
   local selected=storage:GetItem("AcPreferredLocaleV1")
   if type(selected)~="string"or selected==""then return result end
   local value=table.clone(result)
   value.signupAndLoginLocale=selected
   value.generalExperienceLocale=selected
   return value
  end)
 end
end
