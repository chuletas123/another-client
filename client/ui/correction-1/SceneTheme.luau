-- Tint only the native editor's background model. Character materials,
-- lights and user-selected photobooth scenes are deliberately untouched.
return function(manager)
 local core=game:GetService("CorePackages")
 local registry=require(core.Workspace.Packages.LocalStorage)
 local lighting=game:GetService("Lighting")
 local function paint(self)
  if game.PlaceId~=0 then return end
  local themes=registry._acVisualThemes
  if not themes or not self._acSceneThemeRecords then return end
  for object,record in pairs(self._acSceneThemeRecords)do
   pcall(function()object[record.property]=record.value end)
  end
  self._acSceneThemeRecords={}
  if not themes.isEnabled()or themes.getTheme()=="Default"then return end
  local colors=themes.getPalette(themes.getTheme(),themes.getColorMode()=="Light")
  local color=colors and colors.background
  if not color then return end
  local scene=self.newBackgroundScene or self.currentScene
  if not scene then return end
  if self.currentScene and self.defaultScenes and scene.Name~=self.defaultScenes.light and scene.Name~=self.defaultScenes.dark then return end
  for _,object in ipairs(scene:GetDescendants())do
   local property=if object:IsA("BasePart")then "Color"elseif object:IsA("Texture")or object:IsA("Decal")then "Color3"else nil
   if property then
    self._acSceneThemeRecords[object]={property=property,value=object[property]}
    object[property]=color
   end
  end
  self._acSceneThemeRecords[lighting]={property="FogColor",value=lighting.FogColor}
  lighting.FogColor=color
 end
 local start=manager.start
 function manager:start(...)
  self._acSceneThemeRecords={}
  local result=table.pack(start(self,...))
  local themes=registry._acVisualThemes
  if themes and not self._acSceneThemeLink then self._acSceneThemeLink=themes.subscribe(function()paint(self)end)end
  paint(self)
  return table.unpack(result,1,result.n)
 end
 for _,method in ipairs({"updateTheme","pickScene"})do
  local original=manager[method]
  if original then manager[method]=function(self,...)
   for object,record in pairs(self._acSceneThemeRecords or{})do pcall(function()object[record.property]=record.value end)end
   self._acSceneThemeRecords=if self._acSceneThemeRecords then {}else nil
   local result=table.pack(original(self,...));paint(self);return table.unpack(result,1,result.n)
  end end
 end
 local stop=manager.stop
 function manager:stop(...)
  if self._acSceneThemeLink then self._acSceneThemeLink:Disconnect();self._acSceneThemeLink=nil end
  for object,record in pairs(self._acSceneThemeRecords or{})do pcall(function()object[record.property]=record.value end)end
  self._acSceneThemeRecords=nil
  return stop(self,...)
 end
 return manager
end
