CREATE TABLE [dbo].[Users]
(
	[UserId] INT NOT NULL PRIMARY KEY IDENTITY, 
    [Username] VARCHAR(255) NOT NULL, 
    [Email] VARCHAR(255) NOT NULL UNIQUE, 
    [Password] VARCHAR(255) NOT NULL, 
    [RoleId] INT NOT NULL, 
    [Status] BIT NOT NULL DEFAULT 1, 
    [CreatedAt] DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP, 
    [UpdatedAt] DATETIME NULL, 
    [RecoveryToken] VARCHAR(MAX) NULL, 
    [RecoveryTokenExpiration] DATETIME NULL, 
    [AceptTerms] BIT NOT NULL, 
    [IsBlocked] BIT NOT NULL DEFAULT 0, 
    [ScanId] INT NULL, 
    [AvatarUrl] VARCHAR(500) NULL,
    [AuthProvider] VARCHAR(30) NOT NULL DEFAULT 'LOCAL',
    [HasLocalPassword] BIT NOT NULL DEFAULT 1,
    [RefreshToken] VARCHAR(255) NULL,
    [RefreshTokenExpiration] DATETIME NULL,
    CONSTRAINT [FK_Users_Roles] FOREIGN KEY ([RoleId]) REFERENCES [Roles]([RoleId])
)
