USE [PolarisCARDB];
GO

-- Generated from the EF Core InitialCreate migration.

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE SEQUENCE [CarNumberSequence] START WITH 1001 INCREMENT BY 1 NO CYCLE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [DisplayName] nvarchar(200) NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [CorrectiveActions] (
        [Id] uniqueidentifier NOT NULL,
        [CarNumber] nvarchar(40) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(4000) NOT NULL,
        [Source] nvarchar(40) NOT NULL,
        [Severity] nvarchar(40) NOT NULL,
        [Plant] nvarchar(150) NOT NULL,
        [Line] nvarchar(100) NULL,
        [PartNumber] nvarchar(100) NULL,
        [Status] nvarchar(40) NOT NULL,
        [InitiatorId] nvarchar(450) NOT NULL,
        [OwnerId] nvarchar(450) NULL,
        [ApproverId] nvarchar(450) NULL,
        [DueDate] date NULL,
        [ContainmentAction] nvarchar(4000) NULL,
        [RootCause] nvarchar(4000) NULL,
        [CorrectiveActionPlan] nvarchar(4000) NULL,
        [VerificationNotes] nvarchar(4000) NULL,
        [CancellationComment] nvarchar(4000) NULL,
        [CreatedAt] datetimeoffset NOT NULL DEFAULT (TODATETIMEOFFSET(SYSUTCDATETIME(), '+00:00')),
        [CreatedBy] nvarchar(450) NOT NULL,
        [UpdatedAt] datetimeoffset NULL,
        [UpdatedBy] nvarchar(450) NULL,
        [ClosedAt] datetimeoffset NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CorrectiveActions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CorrectiveActions_AspNetUsers_ApproverId] FOREIGN KEY ([ApproverId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CorrectiveActions_AspNetUsers_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CorrectiveActions_AspNetUsers_InitiatorId] FOREIGN KEY ([InitiatorId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CorrectiveActions_AspNetUsers_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CorrectiveActions_AspNetUsers_UpdatedBy] FOREIGN KEY ([UpdatedBy]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [CarAttachments] (
        [Id] uniqueidentifier NOT NULL,
        [CarId] uniqueidentifier NOT NULL,
        [FileName] nvarchar(255) NOT NULL,
        [ContentType] nvarchar(150) NOT NULL,
        [StorageKey] nvarchar(255) NOT NULL,
        [Sha256] nchar(64) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [UploadedBy] nvarchar(450) NOT NULL,
        [UploadedAt] datetimeoffset NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        [DeletedBy] nvarchar(450) NULL,
        CONSTRAINT [PK_CarAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CarAttachments_Size] CHECK ([SizeBytes] > 0 AND [SizeBytes] <= 26214400),
        CONSTRAINT [FK_CarAttachments_AspNetUsers_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CarAttachments_AspNetUsers_UploadedBy] FOREIGN KEY ([UploadedBy]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CarAttachments_CorrectiveActions_CarId] FOREIGN KEY ([CarId]) REFERENCES [CorrectiveActions] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [CarHistory] (
        [Id] uniqueidentifier NOT NULL,
        [CarId] uniqueidentifier NOT NULL,
        [ActorId] nvarchar(450) NOT NULL,
        [OccurredAt] datetimeoffset NOT NULL,
        [EventType] nvarchar(60) NOT NULL,
        [Field] nvarchar(100) NULL,
        [OldValue] nvarchar(max) NULL,
        [NewValue] nvarchar(max) NULL,
        [Comment] nvarchar(4000) NULL,
        CONSTRAINT [PK_CarHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CarHistory_AspNetUsers_ActorId] FOREIGN KEY ([ActorId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CarHistory_CorrectiveActions_CarId] FOREIGN KEY ([CarId]) REFERENCES [CorrectiveActions] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE TABLE [NotificationOutbox] (
        [Id] uniqueidentifier NOT NULL,
        [CarId] uniqueidentifier NULL,
        [Type] nvarchar(40) NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [DeduplicationKey] nvarchar(256) NOT NULL,
        [Recipient] nvarchar(320) NOT NULL,
        [Payload] nvarchar(max) NOT NULL,
        [Attempts] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [NextAttemptAt] datetimeoffset NOT NULL,
        [ProcessedAt] datetimeoffset NULL,
        [LastError] nvarchar(1000) NULL,
        CONSTRAINT [PK_NotificationOutbox] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_NotificationOutbox_CorrectiveActions_CarId] FOREIGN KEY ([CarId]) REFERENCES [CorrectiveActions] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CarAttachments_CarId] ON [CarAttachments] ([CarId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CarAttachments_DeletedBy] ON [CarAttachments] ([DeletedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CarAttachments_StorageKey] ON [CarAttachments] ([StorageKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CarAttachments_UploadedBy] ON [CarAttachments] ([UploadedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CarHistory_ActorId] ON [CarHistory] ([ActorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CarHistory_CarId_OccurredAt] ON [CarHistory] ([CarId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_ApproverId] ON [CorrectiveActions] ([ApproverId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CorrectiveActions_CarNumber] ON [CorrectiveActions] ([CarNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_CreatedBy] ON [CorrectiveActions] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_DueDate] ON [CorrectiveActions] ([DueDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_InitiatorId] ON [CorrectiveActions] ([InitiatorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_OwnerId] ON [CorrectiveActions] ([OwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_Plant] ON [CorrectiveActions] ([Plant]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_Severity] ON [CorrectiveActions] ([Severity]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_Status] ON [CorrectiveActions] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CorrectiveActions_UpdatedBy] ON [CorrectiveActions] ([UpdatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_NotificationOutbox_CarId] ON [NotificationOutbox] ([CarId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_NotificationOutbox_DeduplicationKey] ON [NotificationOutbox] ([DeduplicationKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_NotificationOutbox_Status_NextAttemptAt] ON [NotificationOutbox] ([Status], [NextAttemptAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    EXEC(N'CREATE TRIGGER [dbo].[TR_CarHistory_AppendOnly]
        ON [dbo].[CarHistory] AFTER UPDATE, DELETE
        AS
        BEGIN
            SET NOCOUNT ON;
            THROW 51001, ''CAR history is append-only.'', 1;
        END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204074725_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204074725_InitialCreate', N'10.0.12');
END;

COMMIT;
GO


