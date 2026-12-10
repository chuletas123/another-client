return function()
 local policy={}
 function policy.avatar(page)
  return type(page)=="string"and (string.sub(page,1,16)=="AvatarExperience"or page=="AvatarEditor"or page=="Catalog")
 end
 function policy.overlay(page)
  return page=="ProfilePlatform"or page=="ViewProfile"or page=="ViewUserProfile"
 end
 function policy.transparent(page)return policy.avatar(page)or policy.overlay(page)end
 return policy
end
