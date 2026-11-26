CREATE TABLE [dbo].[ForumReactions] (
    [ReactionId] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [PostId] INT NOT NULL,
    [CommentId] INT NULL,
    [UserId] INT NOT NULL,
    [ReactionKey] NVARCHAR(64) NOT NULL,
    [CreatedAt] DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT [FK_ForumReactions_ForumPosts] FOREIGN KEY ([PostId]) REFERENCES [ForumPosts]([PostId]) ON DELETE CASCADE,
    CONSTRAINT [FK_ForumReactions_Users] FOREIGN KEY ([UserId]) REFERENCES [Users]([UserId])
);
GO

CREATE NONCLUSTERED INDEX [IX_ForumReactions_Post_Comment]
    ON [dbo].[ForumReactions] ([PostId], [CommentId]);
GO
