/*
  FarmeORT - Batallas de Aura (DA2 - Obligatorio 2)
  Script: BASE VACIA

  Crea la base de datos FarmeOrt con todo el esquema (tablas, indices, claves) y los datos
  minimos que necesita la aplicacion:
    - la cuenta del administrador por defecto (admin@FarmeOrt.test);
    - la regla de ELO "Estandar" (K = 32), asignada por defecto a los torneos.
  No contiene otros datos.

  Es el script idempotente generado por EF Core a partir de las migraciones del repositorio
  (dotnet ef migrations script --idempotent): se puede ejecutar mas de una vez y solo aplica
  las migraciones que falten. Tambien actualiza una base creada con el script de la primera
  entrega (agrega reglas de ELO, suspension de torneos y auditoria).

  El archivo esta en UTF-8 (con BOM) porque el nombre de la regla lleva tilde.

  Uso: ejecutarlo en SQL Server Management Studio / Azure Data Studio, o con
  sqlcmd -S <servidor> -U <usuario> -P <clave> -C -b -i FarmeOrt_BaseVacia.sql
*/
IF DB_ID(N'FarmeOrt') IS NULL
BEGIN
    CREATE DATABASE [FarmeOrt];
END;
GO

USE [FarmeOrt];
GO

SET QUOTED_IDENTIFIER ON;
GO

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
    WHERE [MigrationId] = N'20260921193322_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Surname] nvarchar(max) NOT NULL,
        [Email] nvarchar(450) NOT NULL,
        [Nickname] nvarchar(450) NOT NULL,
        [PasswordHash] nvarchar(max) NOT NULL,
        [Birthday] date NOT NULL,
        [Role] int NOT NULL,
        [Elo] int NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260921193322_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260921193322_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Nickname] ON [Users] ([Nickname]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260921193322_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260921193322_InitialCreate', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926175526_AddTournament'
)
BEGIN
    CREATE TABLE [Tournaments] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [StartDate] datetime2 NOT NULL,
        [EndDate] datetime2 NOT NULL,
        [Capacity] int NOT NULL,
        [OrganizerId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_Tournaments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Tournaments_Users_OrganizerId] FOREIGN KEY ([OrganizerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926175526_AddTournament'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Tournaments_Code] ON [Tournaments] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926175526_AddTournament'
)
BEGIN
    CREATE INDEX [IX_Tournaments_OrganizerId] ON [Tournaments] ([OrganizerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926175526_AddTournament'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260926175526_AddTournament', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926203406_AddSkills'
)
BEGIN
    CREATE TABLE [Skills] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Category] nvarchar(max) NOT NULL,
        [Difficulty] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Skills] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926203406_AddSkills'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Skills_Code] ON [Skills] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260926203406_AddSkills'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260926203406_AddSkills', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260929211641_AddPlayerSkills'
)
BEGIN
    CREATE TABLE [PlayerSkills] (
        [PlayerId] uniqueidentifier NOT NULL,
        [SkillId] uniqueidentifier NOT NULL,
        [MasteryLevel] int NOT NULL,
        [DeclaredAt] date NOT NULL,
        CONSTRAINT [PK_PlayerSkills] PRIMARY KEY ([PlayerId], [SkillId]),
        CONSTRAINT [FK_PlayerSkills_Skills_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Skills] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PlayerSkills_Users_PlayerId] FOREIGN KEY ([PlayerId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260929211641_AddPlayerSkills'
)
BEGIN
    CREATE INDEX [IX_PlayerSkills_SkillId] ON [PlayerSkills] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260929211641_AddPlayerSkills'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260929211641_AddPlayerSkills', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE TABLE [Enrollments] (
        [Id] uniqueidentifier NOT NULL,
        [PlayerId] uniqueidentifier NOT NULL,
        [TournamentId] uniqueidentifier NOT NULL,
        [RegisteredAt] datetime2 NOT NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_Enrollments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Enrollments_Tournaments_TournamentId] FOREIGN KEY ([TournamentId]) REFERENCES [Tournaments] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Enrollments_Users_PlayerId] FOREIGN KEY ([PlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE TABLE [RequiredSkills] (
        [RequiredSkillsId] uniqueidentifier NOT NULL,
        [TournamentId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_RequiredSkills] PRIMARY KEY ([RequiredSkillsId], [TournamentId]),
        CONSTRAINT [FK_RequiredSkills_Skills_RequiredSkillsId] FOREIGN KEY ([RequiredSkillsId]) REFERENCES [Skills] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_RequiredSkills_Tournaments_TournamentId] FOREIGN KEY ([TournamentId]) REFERENCES [Tournaments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE INDEX [IX_Enrollments_PlayerId] ON [Enrollments] ([PlayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE INDEX [IX_Enrollments_TournamentId] ON [Enrollments] ([TournamentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    CREATE INDEX [IX_RequiredSkills_TournamentId] ON [RequiredSkills] ([TournamentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930065127_AddRequiredSkillsAndEnrollments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260930065127_AddRequiredSkillsAndEnrollments', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930214933_AddAcceptedEnrollmentIndex'
)
BEGIN
    DROP INDEX [IX_Enrollments_TournamentId] ON [Enrollments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930214933_AddAcceptedEnrollmentIndex'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Enrollments_TournamentId_PlayerId] ON [Enrollments] ([TournamentId], [PlayerId]) WHERE [Status] = 0');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260930214933_AddAcceptedEnrollmentIndex'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260930214933_AddAcceptedEnrollmentIndex', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE TABLE [Rounds] (
        [Id] uniqueidentifier NOT NULL,
        [TournamentId] uniqueidentifier NOT NULL,
        [Number] int NOT NULL,
        CONSTRAINT [PK_Rounds] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Rounds_Tournaments_TournamentId] FOREIGN KEY ([TournamentId]) REFERENCES [Tournaments] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE TABLE [Battles] (
        [Id] uniqueidentifier NOT NULL,
        [RoundId] uniqueidentifier NOT NULL,
        [PlayerAId] uniqueidentifier NOT NULL,
        [PlayerBId] uniqueidentifier NOT NULL,
        [StartingPlayerId] uniqueidentifier NOT NULL,
        [CurrentPlayerId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        [WinnerId] uniqueidentifier NULL,
        CONSTRAINT [PK_Battles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Battles_Rounds_RoundId] FOREIGN KEY ([RoundId]) REFERENCES [Rounds] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Battles_Users_CurrentPlayerId] FOREIGN KEY ([CurrentPlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Battles_Users_PlayerAId] FOREIGN KEY ([PlayerAId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Battles_Users_PlayerBId] FOREIGN KEY ([PlayerBId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Battles_Users_StartingPlayerId] FOREIGN KEY ([StartingPlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Battles_Users_WinnerId] FOREIGN KEY ([WinnerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_CurrentPlayerId] ON [Battles] ([CurrentPlayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_PlayerAId] ON [Battles] ([PlayerAId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_PlayerBId] ON [Battles] ([PlayerBId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_RoundId] ON [Battles] ([RoundId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_StartingPlayerId] ON [Battles] ([StartingPlayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE INDEX [IX_Battles_WinnerId] ON [Battles] ([WinnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Rounds_TournamentId_Number] ON [Rounds] ([TournamentId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261001233315_AddRoundsAndBattles'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261001233315_AddRoundsAndBattles', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Battles]') AND [c].[name] = N'CurrentPlayerId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Battles] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Battles] ALTER COLUMN [CurrentPlayerId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    CREATE TABLE [SkillLaunches] (
        [Id] uniqueidentifier NOT NULL,
        [BattleId] uniqueidentifier NOT NULL,
        [TurnNumber] int NOT NULL,
        [PlayerId] uniqueidentifier NOT NULL,
        [SkillId] uniqueidentifier NOT NULL,
        [LaunchedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SkillLaunches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SkillLaunches_Battles_BattleId] FOREIGN KEY ([BattleId]) REFERENCES [Battles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SkillLaunches_Skills_SkillId] FOREIGN KEY ([SkillId]) REFERENCES [Skills] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SkillLaunches_Users_PlayerId] FOREIGN KEY ([PlayerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SkillLaunches_BattleId_TurnNumber] ON [SkillLaunches] ([BattleId], [TurnNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    CREATE INDEX [IX_SkillLaunches_PlayerId] ON [SkillLaunches] ([PlayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    CREATE INDEX [IX_SkillLaunches_SkillId] ON [SkillLaunches] ([SkillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002175343_AddSkillLaunches'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261002175343_AddSkillLaunches', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002203223_AddBattleResolution'
)
BEGIN
    ALTER TABLE [Battles] ADD [Comment] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002203223_AddBattleResolution'
)
BEGIN
    ALTER TABLE [Battles] ADD [EloChangePlayerA] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002203223_AddBattleResolution'
)
BEGIN
    ALTER TABLE [Battles] ADD [EloChangePlayerB] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261002203223_AddBattleResolution'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261002203223_AddBattleResolution', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261003153125_AddUserIsActive'
)
BEGIN
    ALTER TABLE [Users] ADD [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261003153125_AddUserIsActive'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261003153125_AddUserIsActive', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004010408_AddTournamentChampion'
)
BEGIN
    ALTER TABLE [Tournaments] ADD [ChampionId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004010408_AddTournamentChampion'
)
BEGIN
    CREATE INDEX [IX_Tournaments_ChampionId] ON [Tournaments] ([ChampionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004010408_AddTournamentChampion'
)
BEGIN
    ALTER TABLE [Tournaments] ADD CONSTRAINT [FK_Tournaments_Users_ChampionId] FOREIGN KEY ([ChampionId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004010408_AddTournamentChampion'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261004010408_AddTournamentChampion', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005223119_AddDefaultAdministrator'
)
BEGIN
    INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash],
        [Birthday], [Role], [Elo], [IsActive])
    SELECT 'e861d0dc-e5d5-415d-9703-1033b55eb3c5', 'FarmeOrt', 'Administrator',
        'admin@FarmeOrt.test', 'admin',
        '600000.jTZ50+jrYF6oH39n0o23fA==.u137ZReUnRXwdxz5k+4NHOcVuZfP9LwKDM5AjI7ah4Y=',
        '1990-01-01', 2, 1200, 1
    WHERE NOT EXISTS (
        SELECT 1 FROM [Users] WHERE [Role] = 2 AND [IsActive] = 1
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261005223119_AddDefaultAdministrator'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261005223119_AddDefaultAdministrator', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    ALTER TABLE [Tournaments] ADD [EloRuleId] uniqueidentifier NOT NULL DEFAULT '6f1f2a54-3b0e-4d57-9a38-0c7f4b6f2d11';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    CREATE TABLE [EloRules] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(30) NOT NULL,
        [KFactor] int NOT NULL,
        CONSTRAINT [PK_EloRules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'KFactor', N'Name') AND [object_id] = OBJECT_ID(N'[EloRules]'))
        SET IDENTITY_INSERT [EloRules] ON;
    EXEC(N'INSERT INTO [EloRules] ([Id], [KFactor], [Name])
    VALUES (''6f1f2a54-3b0e-4d57-9a38-0c7f4b6f2d11'', 32, N''Estándar'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'KFactor', N'Name') AND [object_id] = OBJECT_ID(N'[EloRules]'))
        SET IDENTITY_INSERT [EloRules] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    CREATE INDEX [IX_Tournaments_EloRuleId] ON [Tournaments] ([EloRuleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EloRules_Name] ON [EloRules] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    ALTER TABLE [Tournaments] ADD CONSTRAINT [FK_Tournaments_EloRules_EloRuleId] FOREIGN KEY ([EloRuleId]) REFERENCES [EloRules] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261106193032_AddEloRules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261106193032_AddEloRules', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109033321_AddTournamentSuspension'
)
BEGIN
    ALTER TABLE [Tournaments] ADD [SuspensionReason] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261109033321_AddTournamentSuspension'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261109033321_AddTournamentSuspension', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110024620_AddAuditEntries'
)
BEGIN
    CREATE TABLE [AuditEntries] (
        [Id] uniqueidentifier NOT NULL,
        [OccurredAt] datetime2 NOT NULL,
        [Entity] nvarchar(20) NOT NULL,
        [EntityId] uniqueidentifier NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [UserNickname] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_AuditEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AuditEntries_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110024620_AddAuditEntries'
)
BEGIN
    CREATE INDEX [IX_AuditEntries_Entity_EntityId_OccurredAt] ON [AuditEntries] ([Entity], [EntityId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110024620_AddAuditEntries'
)
BEGIN
    CREATE INDEX [IX_AuditEntries_UserId] ON [AuditEntries] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261110024620_AddAuditEntries'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261110024620_AddAuditEntries', N'10.0.12');
END;

COMMIT;
GO

