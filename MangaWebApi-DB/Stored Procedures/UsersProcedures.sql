CREATE PROCEDURE [dbo].[UsersProcedures]
	@UserId INT = NULL,
	@Username VARCHAR(255) = NULL,
	@Email VARCHAR(255) = NULL,
	@Password VARCHAR(255) = NULL,
	@RoleId INT = NULL,
	@Status BIT = NULL,
	@CreatedAt DATETIME = NULL,
	@UpdatedAt DATETIME = NULL,
	@RecoveryToken VARCHAR(MAX) = NULL,
	@RecoveryTokenExpiration DATETIME = NULL,
	@AceptTerms BIT = NULL,
	@IsBlocked BIT = NULL,
	@ScanId INT = NULL,
	@AvatarUrl VARCHAR(500) = NULL,
	@AuthProvider VARCHAR(30) = NULL,
	@HasLocalPassword BIT = NULL,
	@RefreshToken VARCHAR(255) = NULL,
	@RefreshTokenExpiration DATETIME = NULL,
	@Action INT
AS
BEGIN
	SET NOCOUNT ON;

	-- =========================================================================
	-- ACTION 1: SELECT (Buscar usuario por UserId, Email o Username)
	-- =========================================================================
	IF @Action = 1
	BEGIN
		SELECT 
			u.[UserId],
			u.[Username],
			u.[Email],
			u.[Password],
			u.[RoleId],
			r.[RoleName],
			r.[IsOwnerRole],
			u.[Status],
			u.[CreatedAt],
			u.[UpdatedAt],
			u.[RecoveryToken],
			u.[RecoveryTokenExpiration],
			u.[AceptTerms],
			u.[IsBlocked],
			u.[ScanId],
			u.[AvatarUrl],
			u.[AuthProvider],
			u.[HasLocalPassword]
		FROM [dbo].[Users] u 
		LEFT JOIN [dbo].[Roles] r ON r.[RoleId] = u.[RoleId]
		WHERE 
			(@UserId IS NULL OR u.[UserId] = @UserId)
			AND (@Email IS NULL OR u.[Email] = @Email)
			AND (@Username IS NULL OR u.[Username] = @Username);
	END

	-- =========================================================================
	-- ACTION 2: INSERT / REGISTER (Registro de nuevo usuario)
	-- =========================================================================
	IF @Action = 2
	BEGIN
		IF EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = TRIM(@Username))
		BEGIN
			SELECT 409 AS [Status], 'The username already exists' AS [ErrorDescription];
			RETURN;
		END

		IF EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = TRIM(@Email))
		BEGIN
			SELECT 409 AS [Status], 'This email already exists' AS [ErrorDescription];
			RETURN;
		END

		BEGIN TRY
			INSERT INTO [dbo].[Users] 
			(
				[Username],
				[Email],
				[Password],
				[RoleId],
				[Status],
				[CreatedAt],
				[AceptTerms],
				[IsBlocked],
				[AuthProvider],
				[HasLocalPassword]
			)
			VALUES 
			(
				TRIM(@Username),
				TRIM(@Email),
				@Password,
				ISNULL(@RoleId, 1), -- 1: CLIENTE
				1,
				CURRENT_TIMESTAMP,
				ISNULL(@AceptTerms, 1),
				0,
				ISNULL(@AuthProvider, 'LOCAL'),
				ISNULL(@HasLocalPassword, 1)
			);

			SELECT 200 AS [Status], SCOPE_IDENTITY() AS [NewUserId];
		END TRY
		BEGIN CATCH
			SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
		END CATCH
	END

	-- =========================================================================
	-- ACTION 3: SET RECOVERY TOKEN (Guardar token y fecha de expiración)
	-- =========================================================================
	IF @Action = 3
	BEGIN
		IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = TRIM(@Email))
		BEGIN
			SELECT 404 AS [Status], 'No user found with this email' AS [ErrorDescription];
			RETURN;
		END

		BEGIN TRY
			UPDATE [dbo].[Users]
			SET 
				[RecoveryToken] = @RecoveryToken,
				[RecoveryTokenExpiration] = ISNULL(@RecoveryTokenExpiration, DATEADD(minute, 30, CURRENT_TIMESTAMP))
			WHERE [Email] = TRIM(@Email);

			SELECT 200 AS [Status];
		END TRY
		BEGIN CATCH
			SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
		END CATCH
	END

	-- =========================================================================
	-- ACTION 4: VALIDATE RECOVERY TOKEN (Comprobar vigencia del token)
	-- =========================================================================
	IF @Action = 4
	BEGIN
		DECLARE @FoundUserId INT = NULL;

		SELECT @FoundUserId = [UserId]
		FROM [dbo].[Users]
		WHERE 
			[Email] = TRIM(@Email)
			AND [RecoveryToken] = @RecoveryToken
			AND [RecoveryTokenExpiration] >= CURRENT_TIMESTAMP;

		IF @FoundUserId IS NOT NULL
		BEGIN
			SELECT 200 AS [Status], 'Token is valid' AS [ErrorDescription];
		END
		ELSE
		BEGIN
			SELECT 400 AS [Status], 'Invalid or expired recovery token' AS [ErrorDescription];
		END
	END

	-- =========================================================================
	-- ACTION 5: RESET PASSWORD (Restablecer contraseña usando token válido)
	-- =========================================================================
	IF @Action = 5
	BEGIN
		IF NOT EXISTS (
			SELECT 1 FROM [dbo].[Users] 
			WHERE [Email] = TRIM(@Email) 
			AND [RecoveryToken] = @RecoveryToken 
			AND [RecoveryTokenExpiration] >= CURRENT_TIMESTAMP
		)
		BEGIN
			SELECT 400 AS [Status], 'Invalid or expired recovery token' AS [ErrorDescription];
			RETURN;
		END

		BEGIN TRY
			UPDATE [dbo].[Users]
			SET 
				[Password] = @Password,
				[HasLocalPassword] = 1,
				[RecoveryToken] = NULL,
				[RecoveryTokenExpiration] = NULL,
				[UpdatedAt] = CURRENT_TIMESTAMP
			WHERE [Email] = TRIM(@Email);

			SELECT 200 AS [Status];
		END TRY
		BEGIN CATCH
			SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
		END CATCH
	END

	-- =========================================================================
	-- ACTION 6: CHANGE PASSWORD (Cambio de contraseña de usuario autenticado)
	-- =========================================================================
	IF @Action = 6
	BEGIN
		IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = @UserId)
		BEGIN
			SELECT 404 AS [Status], 'User not found' AS [ErrorDescription];
			RETURN;
		END

		BEGIN TRY
			UPDATE [dbo].[Users]
			SET 
				[Password] = @Password,
				[HasLocalPassword] = 1,
				[UpdatedAt] = CURRENT_TIMESTAMP
			WHERE [UserId] = @UserId;

			SELECT 200 AS [Status];
		END TRY
		BEGIN CATCH
			SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
		END CATCH
	END

	-- =========================================================================
	-- ACTION 7: UPDATE PROFILE (Actualizar datos de perfil)
	-- =========================================================================
	IF @Action = 7
	BEGIN
		IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = @UserId)
		BEGIN
			SELECT 404 AS [Status], 'User not found' AS [ErrorDescription];
			RETURN;
		END

		-- Validar si el nuevo username ya lo usa otra persona
		IF @Username IS NOT NULL AND EXISTS (
			SELECT 1 FROM [dbo].[Users] 
			WHERE [Username] = TRIM(@Username) AND [UserId] <> @UserId
		)
		BEGIN
			SELECT 409 AS [Status], 'This username is already taken by another account' AS [ErrorDescription];
			RETURN;
		END

		-- Validar si el nuevo email ya lo usa otra persona
		IF @Email IS NOT NULL AND EXISTS (
			SELECT 1 FROM [dbo].[Users] 
			WHERE [Email] = TRIM(@Email) AND [UserId] <> @UserId
		)
		BEGIN
			SELECT 409 AS [Status], 'This email is already registered by another account' AS [ErrorDescription];
			RETURN;
		END

		BEGIN TRY
			UPDATE [dbo].[Users]
			SET 
				[Username] = ISNULL(TRIM(@Username), [Username]),
				[Email] = ISNULL(TRIM(@Email), [Email]),
				[UpdatedAt] = CURRENT_TIMESTAMP
			WHERE [UserId] = @UserId;

			SELECT 200 AS [Status];
		END TRY
		BEGIN CATCH
			SELECT 500 AS [Status], ERROR_MESSAGE() AS [ErrorDescription];
		END CATCH
	END

	-- =========================================================================
	-- ACTION 8: UPDATE AVATAR (Actualizar foto de perfil)
	-- =========================================================================
	IF @Action = 8
	BEGIN
		IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = @UserId)
		BEGIN
			SELECT 404 AS [Status], 'User not found' AS [ErrorDescription];
			RETURN;
		END

		UPDATE [dbo].[Users]
		SET [AvatarUrl] = @AvatarUrl,
			[UpdatedAt] = CURRENT_TIMESTAMP
		WHERE [UserId] = @UserId;

		SELECT 200 AS [Status];
	END

	-- =========================================================================
	-- ACTION 9: SAVE REFRESH TOKEN
	-- =========================================================================
	IF @Action = 9
	BEGIN
		UPDATE [dbo].[Users]
		SET [RefreshToken] = @RefreshToken,
			[RefreshTokenExpiration] = @RefreshTokenExpiration
		WHERE [UserId] = @UserId;

		SELECT 200 AS [Status];
	END

	-- =========================================================================
	-- ACTION 10: GET USER BY VALID REFRESH TOKEN
	-- =========================================================================
	IF @Action = 10
	BEGIN
		SELECT TOP 1
			u.[UserId],
			u.[Username],
			u.[Email],
			u.[RoleId],
			u.[IsBlocked],
			u.[ScanId],
			u.[AvatarUrl],
			u.[AuthProvider],
			u.[HasLocalPassword]
		FROM [dbo].[Users] u
		WHERE u.[RefreshToken] = @RefreshToken
		  AND u.[RefreshTokenExpiration] IS NOT NULL
		  AND u.[RefreshTokenExpiration] >= GETUTCDATE();
	END

	-- =========================================================================
	-- ACTION 11: REVOKE REFRESH TOKEN (Logout)
	-- =========================================================================
	IF @Action = 11
	BEGIN
		UPDATE [dbo].[Users]
		SET [RefreshToken] = NULL,
			[RefreshTokenExpiration] = NULL
		WHERE [UserId] = @UserId;

		SELECT 200 AS [Status];
	END

END
RETURN 0;
