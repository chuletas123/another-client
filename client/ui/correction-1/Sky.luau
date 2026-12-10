return function(original)
 local core=game:GetService("CorePackages")
 local React=require(core.Packages.React)
 local Roblox=require(core.Packages.ReactRoblox)
 local useStyle=require(core.Packages.UIBlox).Core.Style.useStyle
 local registry=require(core.Workspace.Packages.LocalStorage)
 local available={["02223b"]=true,["043b5d"]=true,["043e32"]=true,["062720"]=true,["121215"]=true,["1d2404"]=true,["260808"]=true,["2e3c02"]=true,["300363"]=true,["3f033f"]=true,["410a06"]=true,["470626"]=true,["480b98"]=true,["5d0e5d"]=true,["6b0f0b"]=true,["710437"]=true,["c2f0fa"]=true,["d0f2d1"]=true,["dff1b4"]=true,["eaffea"]=true,["ecfbff"]=true,["ede6ff"]=true,["f4fed5"]=true,["fbe3e9"]=true,["fbf8ff"]=true,["fee2fc"]=true,["ffe5e0"]=true,["fff5fe"]=true,["fff6f8"]=true,["fff8f6"]=true,["ffffff"]=true}
 return function(props)
  local style=useStyle()
  local themes=registry._acVisualThemes
  if game.PlaceId~=0 or not themes or not themes.isEnabled()or themes.getTheme()=="Default"then return React.createElement(original,props)end
  local rgb=style.Theme.BackgroundDefault.Color
  local key=string.format("%02x%02x%02x",math.floor(rgb.R*255+.5),math.floor(rgb.G*255+.5),math.floor(rgb.B*255+.5))
  if not available[key]then return React.createElement(original,props)end
  local texture="rbxasset://textures/ui/AnotherClient/AvatarSky/"..key..".png"
  return Roblox.createPortal({AvatarSceneSky=React.createElement("Sky",{CelestialBodiesShown=false,StarCount=0,
   SkyboxBk=texture,SkyboxDn=texture,SkyboxFt=texture,SkyboxLf=texture,SkyboxRt=texture,SkyboxUp=texture})},game:GetService("Lighting"))
 end
end
