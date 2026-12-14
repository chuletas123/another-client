-- AppChat's toast manager is outside its own native style provider in-game.
-- RoactCompat.oneChild requires one keyed ELEMENT, never a direct portal.
return function(deps)
 local React=deps.React
 local e=React.createElement
 local StyleProvider=deps.UIBlox.App.Style.AppStyleProvider
 local Foundation=deps.Foundation
 return function(Component)
  return function(props)
   return e(StyleProvider,{style={themeName="Dark"}},{
    Content=e(Foundation.FoundationProvider,{theme=Foundation.Enums.Theme.Dark},{
     Content=e(React.Fragment,nil,{Content=e(Component,props)})
    })
   })
  end
 end
end
