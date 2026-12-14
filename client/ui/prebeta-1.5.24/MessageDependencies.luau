-- Paths verified against BOTH currently installed models; no speculative public aliases.
-- Do not require the AppChat package root here: this factory is itself used while
-- AppChat.App is being required, so that would create a circular require.
return function(core)
 local native=core.Packages
 local app=core.Workspace.Packages._Workspace.AppChat
 return {
  React=require(native.React),
  ReactRoblox=require(native.ReactRoblox),
  Foundation=require(native.Foundation),
  BuilderIcons=require(native.BuilderIcons),
  UIBlox=require(native.UIBlox),
  UrlBuilder=require(native.UrlBuilder),
  RoactUtils=require(app.RoactUtils),
  Localization=require(app.Localization),
  LocalStorage=require(app.LocalStorage),
  NavigationRodux=require(app.NavigationRodux),
  RobloxAppEnums=require(app.RobloxAppEnums),
  AppChatModule=app.AppChat,
  NativeNavigateIntoChat=require(app.AppChat.Conversations.Thunks.NavigateIntoChat),
  Screens=require(app.AppChat.EnumScreens),
 }
end
