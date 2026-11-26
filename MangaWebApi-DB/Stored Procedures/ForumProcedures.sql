CREATE PROCEDURE [dbo].[ForumProcedures]
    @PostId INT = NULL,
    @CommentId INT = NULL,
    @UserId INT = NULL,
    @Title VARCHAR(255) = NULL,
    @Content VARCHAR(MAX) = NULL,
    @Topic VARCHAR(100) = NULL,
    @SubTopic VARCHAR(100) = NULL,
    @SortBy VARCHAR(50) = 'Latest',
    @ParentCommentId INT = NULL,
    @MediaUrl VARCHAR(1000) = NULL,
    @ReactionKey NVARCHAR(64) = NULL,
    @Page INT = NULL,
    @PageSize INT = NULL,
    @Action INT
AS
BEGIN
    SET NOCOUNT ON;

    -- =========================================================================
    -- ACTION 1: SELECT (Listar posts con filtros de Topic, SubTopic y Orden)
    -- =========================================================================
    IF @Action = 1
    BEGIN
        SELECT 
            fp.[PostId],
            fp.[Title],
            fp.[Content],
            fp.[Topic],
            fp.[SubTopic],
            fp.[UserId],
            ISNULL(u.[Username], 'Unknown') AS [UserName],
            ISNULL(u.[Email], '') AS [Email],
            u.[AvatarUrl],
            fp.[ViewsCount],
            (SELECT COUNT(1) FROM [dbo].[ForumComments] fc WHERE fc.[PostId] = fp.[PostId]) AS [PostCommentsCount],
            fp.[CreatedAt],
            fp.[UpdatedAt],
            fp.[IsPinned],
            fp.[IsClosed]
        FROM [dbo].[ForumPosts] fp
        LEFT JOIN [dbo].[Users] u ON fp.[UserId] = u.[UserId]
        WHERE 
            (@PostId IS NULL OR fp.[PostId] = @PostId)
            AND (@Topic IS NULL OR fp.[Topic] = @Topic)
            AND (@SubTopic IS NULL OR fp.[SubTopic] = @SubTopic)
        ORDER BY 
            fp.[IsPinned] DESC,
            CASE WHEN @SortBy = 'Older' THEN fp.[CreatedAt] END ASC,
            CASE WHEN @SortBy = 'Popular' THEN fp.[ViewsCount] END DESC,
            CASE WHEN @SortBy = 'Discussions' THEN (SELECT COUNT(1) FROM [dbo].[ForumComments] fc WHERE fc.[PostId] = fp.[PostId]) END DESC,
            fp.[CreatedAt] DESC;
    END

    -- =========================================================================
    -- ACTION 2: INSERT (Crear nueva discusión)
    -- =========================================================================
    IF @Action = 2
    BEGIN
        BEGIN TRY
            INSERT INTO [dbo].[ForumPosts] 
            (
                [Title], 
                [Content], 
                [Topic], 
                [SubTopic], 
                [UserId], 
                [ViewsCount], 
                [CreatedAt], 
                [IsPinned], 
                [IsClosed]
            )
            VALUES 
            (
                TRIM(@Title), 
                TRIM(@Content), 
                TRIM(@Topic), 
                TRIM(@SubTopic), 
                @UserId, 
                0, 
                CURRENT_TIMESTAMP, 
                0, 
                0
            );

            SELECT 200 AS [Status], SCOPE_IDENTITY() AS [NewPostId];
        END TRY
        BEGIN CATCH
            SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
        END CATCH
    END

    -- =========================================================================
    -- ACTION 3: UPDATE (Editar discusión)
    -- =========================================================================
    IF @Action = 3
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM [dbo].[ForumPosts] WHERE [PostId] = @PostId)
        BEGIN
            SELECT 404 AS [Status], 'Discussion not found' AS [ErrorDescription];
            RETURN;
        END

        BEGIN TRY
            UPDATE [dbo].[ForumPosts]
            SET 
                [Title] = ISNULL(TRIM(@Title), [Title]),
                [Content] = ISNULL(TRIM(@Content), [Content]),
                [Topic] = ISNULL(TRIM(@Topic), [Topic]),
                [SubTopic] = ISNULL(TRIM(@SubTopic), [SubTopic]),
                [UpdatedAt] = CURRENT_TIMESTAMP
            WHERE [PostId] = @PostId AND [UserId] = @UserId;

            SELECT 200 AS [Status];
        END TRY
        BEGIN CATCH
            SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
        END CATCH
    END

    -- =========================================================================
    -- ACTION 4: DELETE (Eliminar discusión)
    -- =========================================================================
    IF @Action = 4
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM [dbo].[ForumPosts] WHERE [PostId] = @PostId)
        BEGIN
            SELECT 404 AS [Status], 'Discussion not found' AS [ErrorDescription];
            RETURN;
        END

        BEGIN TRY
            DELETE FROM [dbo].[ForumPosts] WHERE [PostId] = @PostId;
            SELECT 200 AS [Status];
        END TRY
        BEGIN CATCH
            SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
        END CATCH
    END

    -- =========================================================================
    -- ACTION 5: INCREMENT VIEW (Incrementar contador de visitas)
    -- =========================================================================
    IF @Action = 5
    BEGIN
        UPDATE [dbo].[ForumPosts] 
        SET [ViewsCount] = [ViewsCount] + 1 
        WHERE [PostId] = @PostId;

        SELECT 200 AS [Status];
    END

    -- =========================================================================
    -- ACTION 6: GET COMMENTS (Obtener comentarios paginados con citas y media)
    -- =========================================================================
    IF @Action = 6
    BEGIN
        SELECT 
            fc.[CommentId],
            fc.[PostId],
            fc.[UserId],
            fc.[Content],
            fc.[ParentCommentId],
            fc.[MediaUrl],
            fc.[CreatedAt],
            ISNULL(u.[Username], 'Unknown') AS [UserName],
            ISNULL(u.[Email], '') AS [Email],
            u.[AvatarUrl],
            ISNULL(pu.[Username], '') AS [QuotedUserName],
            LEFT(ISNULL(parent.[Content], ''), 220) AS [QuotedContent],
            COUNT(*) OVER() AS [TotalCount]
        FROM [dbo].[ForumComments] fc
        LEFT JOIN [dbo].[Users] u ON fc.[UserId] = u.[UserId]
        LEFT JOIN [dbo].[ForumComments] parent ON fc.[ParentCommentId] = parent.[CommentId]
        LEFT JOIN [dbo].[Users] pu ON parent.[UserId] = pu.[UserId]
        WHERE fc.[PostId] = @PostId
        ORDER BY fc.[CreatedAt] ASC
        OFFSET CASE WHEN @Page IS NOT NULL AND @PageSize IS NOT NULL AND @Page >= 1 AND @PageSize >= 1
                    THEN (@Page - 1) * @PageSize ELSE 0 END ROWS
        FETCH NEXT CASE WHEN @Page IS NOT NULL AND @PageSize IS NOT NULL AND @Page >= 1 AND @PageSize >= 1
                        THEN @PageSize ELSE 2147483647 END ROWS ONLY;
    END

    -- =========================================================================
    -- ACTION 7: ADD COMMENT (Agregar comentario con cita opcional y media)
    -- =========================================================================
    IF @Action = 7
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM [dbo].[ForumPosts] WHERE [PostId] = @PostId)
        BEGIN
            SELECT 404 AS [Status], 'Discussion not found' AS [ErrorDescription];
            RETURN;
        END

        BEGIN TRY
            INSERT INTO [dbo].[ForumComments] ([PostId], [UserId], [Content], [ParentCommentId], [MediaUrl], [CreatedAt])
            VALUES (@PostId, @UserId, ISNULL(TRIM(@Content), ''), @ParentCommentId, @MediaUrl, CURRENT_TIMESTAMP);

            SELECT 200 AS [Status], SCOPE_IDENTITY() AS [NewCommentId];
        END TRY
        BEGIN CATCH
            SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
        END CATCH
    END

    -- =========================================================================
    -- ACTION 8: DELETE COMMENT (Eliminar comentario)
    -- =========================================================================
    IF @Action = 8
    BEGIN
        BEGIN TRY
            DELETE FROM [dbo].[ForumComments] 
            WHERE [CommentId] = @CommentId;

            SELECT 200 AS [Status];
        END TRY
        BEGIN CATCH
            SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
        END CATCH
    END

    -- =========================================================================
    -- ACTION 9: TOGGLE REACTION (Agregar o quitar emoji/sticker en post o comentario)
    -- =========================================================================
    IF @Action = 9
    BEGIN
        IF EXISTS (
            SELECT 1 FROM [dbo].[ForumReactions]
            WHERE [PostId] = @PostId
              AND (([CommentId] IS NULL AND @CommentId IS NULL) OR [CommentId] = @CommentId)
              AND [UserId] = @UserId
              AND [ReactionKey] = @ReactionKey
        )
        BEGIN
            DELETE FROM [dbo].[ForumReactions]
            WHERE [PostId] = @PostId
              AND (([CommentId] IS NULL AND @CommentId IS NULL) OR [CommentId] = @CommentId)
              AND [UserId] = @UserId
              AND [ReactionKey] = @ReactionKey;

            SELECT 200 AS [Status], 'REMOVED' AS [ErrorDescription];
        END
        ELSE
        BEGIN
            INSERT INTO [dbo].[ForumReactions] ([PostId], [CommentId], [UserId], [ReactionKey], [CreatedAt])
            VALUES (@PostId, @CommentId, @UserId, @ReactionKey, CURRENT_TIMESTAMP);

            SELECT 200 AS [Status], 'ADDED' AS [ErrorDescription];
        END
    END

    -- =========================================================================
    -- ACTION 10: GET REACTIONS (Listar reacciones agrupadas por comentario/post)
    -- =========================================================================
    IF @Action = 10
    BEGIN
        SELECT
            fr.[PostId],
            fr.[CommentId],
            fr.[ReactionKey],
            COUNT(1) AS [Count],
            MAX(CASE WHEN @UserId IS NOT NULL AND fr.[UserId] = @UserId THEN 1 ELSE 0 END) AS [UserReacted],
            STRING_AGG(ISNULL(u.[Username], 'User'), ', ') AS [UsersPreview]
        FROM [dbo].[ForumReactions] fr
        LEFT JOIN [dbo].[Users] u ON fr.[UserId] = u.[UserId]
        WHERE fr.[PostId] = @PostId
        GROUP BY fr.[PostId], fr.[CommentId], fr.[ReactionKey]
        ORDER BY [Count] DESC, fr.[ReactionKey] ASC;
    END
END
RETURN 0;
