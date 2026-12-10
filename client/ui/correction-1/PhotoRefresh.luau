return function()
    task.spawn(function()
        local core=game:GetService("CorePackages")
        local UrlBase=require(core.Packages.UrlBuilder).UrlBase
        local http=game:GetService("HttpService")
        local generation=(UrlBase._acPhotoRefreshGeneration or 0)+1
        UrlBase._acPhotoRefreshGeneration=generation
        local deadline=os.clock()+90
        local attempts=0
        local owner=nil
        local function revision(value)return type(value)=="string"and #value==64 and string.match(value,"^[a-f0-9]+$")~=nil end
        local function ready(body)
            if type(body)~="table"or type(body.userId)~="number"or body.userId<=0 or body.userId%1~=0 then return false end
            if owner and owner~=body.userId then return nil end
            owner=body.userId
            if body.ready~=true or type(body.images)~="table"or #body.images~=2 then return false end
            local views={}
            for _,row in ipairs(body.images)do
                if type(row)~="table"or(row.view~="head"and row.view~="body")or views[row.view]then return false end
                if not revision(row.expectedRevision)or row.expectedRevision~=row.publishedRevision then return false end
                views[row.view]=row.expectedRevision
            end
            return if views.head and views.body then {userId=body.userId,head=views.head,body=views.body}else false
        end
        while UrlBase._acPhotoRefreshGeneration==generation and os.clock()<deadline do
            local ok,result=pcall(function()
                local raw=UrlBase._acApiRequest("GET",UrlBase._acOrigin.."/services/avatar/another-client/avatar-editor/photo-status")
                assert(type(raw)=="string"and #raw<=16384)
                return ready(http:JSONDecode(raw))
            end)
            if ok and result==nil then return end
            if ok and result then
                if UrlBase._acPhotoRefreshGeneration~=generation then return end
                local registry=require(core.Workspace.Packages.LocalStorage)
                local shell=registry._acHomeShellV2
                if shell and shell.account~=result.userId then return end
                local function image(view,hash)
                    return "https://assetgame.roblox.com/thumbs/asset.ashx?localKind=avatar&id="..tostring(result.userId).."&view="..view.."&v="..hash
                end
                local head,body=image("head",result.head),image("body",result.body)
                local complete=true
                local loaded=pcall(function()
                    game:GetService("ContentProvider"):PreloadAsync({head,body},function(_,status)
                        if status~=Enum.AssetFetchStatus.Success then complete=false end
                    end)
                end)
                if not loaded or not complete then task.wait(.35);continue end
                if UrlBase._acPhotoRefreshGeneration~=generation or shell and shell.account~=result.userId then return end
                registry._acCompleteAvatarPortrait={userId=result.userId,head=head,body=body}
                local event=registry._acCompleteAvatarPortraitChanged
                if event then event:Fire()end
                if shell and shell.notify then shell.notify()end
                pcall(function()
                    if game:GetEngineFeature("AvatarEditorServiceRefreshAvatarThumbnailEnabled")then
                        game:GetService("AvatarEditorService"):refreshAvatarThumbnails({"AvatarHeadShot","AvatarBust","Avatar"})
                    end
                end)
                print("[ACAvatarPhotos] complete head and body confirmed after editor exit")
                return
            end
            attempts+=1;task.wait(if attempts<5 then .35 else 1)
        end
        if UrlBase._acPhotoRefreshGeneration==generation then warn("[ACAvatarPhotos] keeping previous photo; complete render still pending")end
    end)
end
