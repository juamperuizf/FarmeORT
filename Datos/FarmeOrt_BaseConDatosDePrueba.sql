/*
  FarmeORT - Batallas de Aura (DA2 - Obligatorio 1)
  Script: BASE CON DATOS DE PRUEBA

  Crea la base de datos FarmeOrt (esquema completo, igual que FarmeOrt_BaseVacia.sql) y la
  carga con un escenario de demostracion generado usando la propia API:

    Usuarios (todos con la contrasena FarmeOrt.Test2026!, salvo el administrador)
      Administrador : admin@FarmeOrt.test            contrasena admin.FarmeOrt2026
      Organizadores : valentina.suarez@farmeort.test (valesuarez), martin.techera@farmeort.test (martintech)
      Jugadores     : lucia.fernandez@farmeort.test (luciaf), santiago.rodriguez@farmeort.test (santir),
                      camila.pereira@farmeort.test (camip), mateo.gonzalez@farmeort.test (mateog),
                      sofia.martinez@farmeort.test (sofiam), joaquin.silva@farmeort.test (joaquins),
                      valeria.costa@farmeort.test (valec), nicolas.ferreira@farmeort.test (nicof)
      Usuario dado de baja (inactivo): tomas.alvarez@farmeort.test (tomasa)

    Habilidades : 7 (una inactiva: Antigua Senda), con declaraciones de los jugadores.

    Torneos
      COPAPRIMAVERA  Abierto      5 inscripciones aceptadas y 1 cancelada, habilidad obligatoria Llama de Aura
      RELAMPAGO01    En curso     ronda 1: una batalla en arbitraje y otra resuelta, habilidad obligatoria Rayo Sonico
      FUNDADORES26   Finalizado   dos rondas, campeon mateog
      INVIERNO2026   Cancelado    con inscripciones canceladas
      VERANO2026     Abierto      sin inscripciones

    El ranking queda calculado con las batallas resueltas de los torneos anteriores.

  El script es idempotente: si los datos ya estan cargados no los vuelve a insertar.

  Uso: ejecutarlo en SQL Server Management Studio / Azure Data Studio, o con
  sqlcmd -S <servidor> -U <usuario> -P <clave> -C -b -i FarmeOrt_BaseConDatosDePrueba.sql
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


-- ======================================================================
-- Datos de prueba
-- ======================================================================
SET XACT_ABORT ON;
GO

IF EXISTS (SELECT 1 FROM [Users] WHERE [Nickname] = N'luciaf')
BEGIN
    PRINT N'Los datos de prueba ya estan cargados; no se vuelven a insertar.';
END
ELSE
BEGIN
BEGIN TRANSACTION;

-- Users
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', N'Camila', N'Pereira', N'camila.pereira@farmeort.test', N'camip', N'600000.toGod27RUj33tDpaZcSgNw==.mSpjvOOFwzAwJg2VXGFNI9I/ZES/y4jQLmXEkYaLmy8=', '2003-11-05T00:00:00.0000000', 0, 1184, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('463D3BE8-B060-4F7B-97C2-F0C157F6852F', N'Joaquin', N'Silva', N'joaquin.silva@farmeort.test', N'joaquins', N'600000.7vjMcY7dhqbo1dr8WXBHrg==.3HvsucRlq2j8o8NSr45G8IKDNNEkOjmCRMBM+VAhyvc=', '2000-12-02T00:00:00.0000000', 0, 1216, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('60599712-9892-464A-8377-FF3F3D5CF1BE', N'Lucia', N'Fernandez', N'lucia.fernandez@farmeort.test', N'luciaf', N'600000.nTxnrUBPSp01udyCEbwBwA==.P7SVQEi6eu//dbjW5v1os6VQ69U9Fu/otgImBzKQvE8=', '1999-02-14T00:00:00.0000000', 0, 1184, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('0554AB96-8506-45A8-9CD3-882131A6AAC3', N'Mateo', N'Gonzalez', N'mateo.gonzalez@farmeort.test', N'mateog', N'600000.mWP1YoUP3YFQUC8jb20QhQ==.+gD/fimneDR5CQy7MLq0hvOBGlmazwvWIVWOPhBlpLM=', '1997-01-30T00:00:00.0000000', 0, 1232, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', N'Nicolas', N'Ferreira', N'nicolas.ferreira@farmeort.test', N'nicof', N'600000.ExoVIJcAm/WuaFKjhke7XQ==.rfdD/aZjTy8WtNsIvwRDF9MixX/kLZkWSrnQv7YgUWQ=', '2002-03-27T00:00:00.0000000', 0, 1200, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('70570C6F-DE71-4263-BEF0-67AE6BC49F20', N'Santiago', N'Rodriguez', N'santiago.rodriguez@farmeort.test', N'santir', N'600000.9VuwhMv0myw+Ak180Ikahg==.mcKhFU+npdmpgPFbYXhSi6v//Cey0efkUab9/jNiOX4=', '2001-07-21T00:00:00.0000000', 0, 1200, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('81007276-88F2-4316-B6C1-F27910ACC85A', N'Sofia', N'Martinez', N'sofia.martinez@farmeort.test', N'sofiam', N'600000.mao+d4JqSgwgs8N9B3mtfQ==.PncTMGGJA/HIt0hG04Csvt0FG3UQfXmUX9tU+hbkScA=', '2005-05-18T00:00:00.0000000', 0, 1184, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('02A26A71-63A3-4EA8-B076-FB8C8A216635', N'Tomas', N'Alvarez', N'tomas.alvarez@farmeort.test', N'tomasa', N'600000.xeKUxEtnTh18lRpn1X1hnQ==.pr/EMv70j8DyGJ5qO1/e23ZEk/J39KZTgQi1QNuoES0=', '1994-06-15T00:00:00.0000000', 0, 1200, 0);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('A62070BB-20DA-40DE-A9D7-82C3353FB24A', N'Valeria', N'Costa', N'valeria.costa@farmeort.test', N'valec', N'600000.IhjFLQgam0snPdF+gQUh0Q==.Fm5TeK+r1asX71z5qM20+BkCkrC3P5vGgo8n4e5tvVo=', '1996-08-09T00:00:00.0000000', 0, 1200, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('B2C00C25-6A3E-4F6C-B3F6-88653F6F76E4', N'Martin', N'Techera', N'martin.techera@farmeort.test', N'martintech', N'600000.lGk2TrPK0ACyaAXOBC0HdA==.3Jo/RepY4ykkacIcTwRQy3I4CDjT1/ZyTE37ujJ4haA=', '1985-09-30T00:00:00.0000000', 1, 1200, 1);
INSERT INTO [Users] ([Id], [Name], [Surname], [Email], [Nickname], [PasswordHash], [Birthday], [Role], [Elo], [IsActive]) VALUES ('15617283-C0CE-4DF8-99A1-78715857F058', N'Valentina', N'Suarez', N'valentina.suarez@farmeort.test', N'valesuarez', N'600000.KVyLR2YH5xfWv7hPxXm+3Q==.lCzO+iL0fPEawALFwD0xmuM2FwRhB8iBMgp1gs7Idkk=', '1988-04-12T00:00:00.0000000', 1, 1200, 1);

-- Skills
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('3A9DA044-372C-4F85-9D1E-F4ECB20CEF50', N'ANTIGUASENDA', N'Antigua Senda', N'Tecnica clasica en desuso retirada del catalogo oficial.', N'Tradicional', 3, 0);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', N'ESCUDOAURA', N'Escudo de Aura', N'Levanta una barrera de aura que absorbe el proximo ataque.', N'Defensiva', 2, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('2CAA240E-0A61-4103-BEC3-FE44B66EFECE', N'FUEGOAURA', N'Llama de Aura', N'Proyecta una llama de aura concentrada contra el rival.', N'Ofensiva', 3, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('45E22A2D-2BC1-4F52-9F25-AA76C683E40F', N'PASOVELOZ', N'Paso Veloz', N'Desplazamiento instantaneo para esquivar el ataque rival.', N'Movilidad', 2, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('1159DCDC-E371-4F55-B387-25A6FA99D8CB', N'RAYOSONICO', N'Rayo Sonico', N'Dispara un rayo de energia a velocidad supersonica.', N'Ofensiva', 4, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('9411092A-EA14-4F08-8AE0-89275B66B0A4', N'SANACION', N'Sanacion Rapida', N'Recupera parte del aura perdida durante el combate.', N'Soporte', 1, 1);
INSERT INTO [Skills] ([Id], [Code], [Name], [Description], [Category], [Difficulty], [IsActive]) VALUES ('00BE2B81-2779-4E27-A71D-E9ADD8DB0E4A', N'TORMENTAGLACIAL', N'Tormenta Glacial', N'Desata una tormenta de hielo que inmoviliza al oponente.', N'Ofensiva', 5, 1);

-- Tournaments
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId]) VALUES ('640F6843-C063-491F-9EBB-EFE1B57394A4', N'COPAPRIMAVERA', N'Copa Aura Primavera', N'Torneo abierto de la temporada de primavera para jugadores de todos los niveles de FarmeORT.', '2026-11-02T00:00:00.0000000', '2026-11-09T00:00:00.0000000', 8, '15617283-C0CE-4DF8-99A1-78715857F058', 0, NULL);
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId]) VALUES ('9E5BD9F2-4111-4232-8824-504856DACF7F', N'FUNDADORES26', N'Copa Fundadores', N'Primer torneo oficial de la liga, con eliminacion directa y un unico campeon al final.', '2026-10-06T00:00:00.0000000', '2026-10-08T00:00:00.0000000', 4, '15617283-C0CE-4DF8-99A1-78715857F058', 2, '0554AB96-8506-45A8-9CD3-882131A6AAC3');
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId]) VALUES ('E2BF4037-067B-4FA9-BBBF-B0CF36F4B075', N'INVIERNO2026', N'Copa Invierno', N'Torneo de invierno que fue cancelado antes de comenzar por la administracion de la liga.', '2026-12-01T00:00:00.0000000', '2026-12-15T00:00:00.0000000', 4, 'B2C00C25-6A3E-4F6C-B3F6-88653F6F76E4', 3, NULL);
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId]) VALUES ('1DEA34BC-451C-4CD6-9063-E8076D218656', N'RELAMPAGO01', N'Torneo Relampago', N'Torneo rapido de cuatro jugadores con una habilidad obligatoria para todos los combates.', '2026-10-06T00:00:00.0000000', '2026-10-13T00:00:00.0000000', 4, 'B2C00C25-6A3E-4F6C-B3F6-88653F6F76E4', 1, NULL);
INSERT INTO [Tournaments] ([Id], [Code], [Name], [Description], [StartDate], [EndDate], [Capacity], [OrganizerId], [Status], [ChampionId]) VALUES ('0B332778-CEC3-45BB-AF3E-6488291CC6E1', N'VERANO2026', N'Desafio de Verano', N'Gran desafio de verano con cupo para dieciseis jugadores, todavia sin inscripciones.', '2026-12-20T00:00:00.0000000', '2027-01-10T00:00:00.0000000', 16, 'B2C00C25-6A3E-4F6C-B3F6-88653F6F76E4', 0, NULL);

-- PlayerSkills
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('70570C6F-DE71-4263-BEF0-67AE6BC49F20', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', 4, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('70570C6F-DE71-4263-BEF0-67AE6BC49F20', '9411092A-EA14-4F08-8AE0-89275B66B0A4', 5, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('70570C6F-DE71-4263-BEF0-67AE6BC49F20', '45E22A2D-2BC1-4F52-9F25-AA76C683E40F', 1, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('70570C6F-DE71-4263-BEF0-67AE6BC49F20', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', 3, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('70570C6F-DE71-4263-BEF0-67AE6BC49F20', '00BE2B81-2779-4E27-A71D-E9ADD8DB0E4A', 4, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('70570C6F-DE71-4263-BEF0-67AE6BC49F20', '3A9DA044-372C-4F85-9D1E-F4ECB20CEF50', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('70570C6F-DE71-4263-BEF0-67AE6BC49F20', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', 5, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '9411092A-EA14-4F08-8AE0-89275B66B0A4', 1, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '45E22A2D-2BC1-4F52-9F25-AA76C683E40F', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', 4, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '00BE2B81-2779-4E27-A71D-E9ADD8DB0E4A', 3, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', 3, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('A62070BB-20DA-40DE-A9D7-82C3353FB24A', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', 4, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('A62070BB-20DA-40DE-A9D7-82C3353FB24A', '9411092A-EA14-4F08-8AE0-89275B66B0A4', 5, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('A62070BB-20DA-40DE-A9D7-82C3353FB24A', '45E22A2D-2BC1-4F52-9F25-AA76C683E40F', 1, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('A62070BB-20DA-40DE-A9D7-82C3353FB24A', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', 3, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('A62070BB-20DA-40DE-A9D7-82C3353FB24A', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0554AB96-8506-45A8-9CD3-882131A6AAC3', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', 1, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0554AB96-8506-45A8-9CD3-882131A6AAC3', '9411092A-EA14-4F08-8AE0-89275B66B0A4', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0554AB96-8506-45A8-9CD3-882131A6AAC3', '45E22A2D-2BC1-4F52-9F25-AA76C683E40F', 3, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0554AB96-8506-45A8-9CD3-882131A6AAC3', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', 5, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('0554AB96-8506-45A8-9CD3-882131A6AAC3', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', 4, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', 5, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', '9411092A-EA14-4F08-8AE0-89275B66B0A4', 1, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', '45E22A2D-2BC1-4F52-9F25-AA76C683E40F', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', 4, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', 3, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('463D3BE8-B060-4F7B-97C2-F0C157F6852F', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', 3, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('463D3BE8-B060-4F7B-97C2-F0C157F6852F', '9411092A-EA14-4F08-8AE0-89275B66B0A4', 4, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('463D3BE8-B060-4F7B-97C2-F0C157F6852F', '45E22A2D-2BC1-4F52-9F25-AA76C683E40F', 5, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('463D3BE8-B060-4F7B-97C2-F0C157F6852F', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('463D3BE8-B060-4F7B-97C2-F0C157F6852F', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', 1, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('81007276-88F2-4316-B6C1-F27910ACC85A', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('81007276-88F2-4316-B6C1-F27910ACC85A', '9411092A-EA14-4F08-8AE0-89275B66B0A4', 3, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('81007276-88F2-4316-B6C1-F27910ACC85A', '45E22A2D-2BC1-4F52-9F25-AA76C683E40F', 4, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('81007276-88F2-4316-B6C1-F27910ACC85A', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', 1, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('81007276-88F2-4316-B6C1-F27910ACC85A', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', 5, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('60599712-9892-464A-8377-FF3F3D5CF1BE', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', 3, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('60599712-9892-464A-8377-FF3F3D5CF1BE', '9411092A-EA14-4F08-8AE0-89275B66B0A4', 4, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('60599712-9892-464A-8377-FF3F3D5CF1BE', '45E22A2D-2BC1-4F52-9F25-AA76C683E40F', 5, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('60599712-9892-464A-8377-FF3F3D5CF1BE', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('60599712-9892-464A-8377-FF3F3D5CF1BE', '00BE2B81-2779-4E27-A71D-E9ADD8DB0E4A', 5, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('60599712-9892-464A-8377-FF3F3D5CF1BE', '3A9DA044-372C-4F85-9D1E-F4ECB20CEF50', 2, '2026-10-06T00:00:00.0000000');
INSERT INTO [PlayerSkills] ([PlayerId], [SkillId], [MasteryLevel], [DeclaredAt]) VALUES ('60599712-9892-464A-8377-FF3F3D5CF1BE', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', 1, '2026-10-06T00:00:00.0000000');

-- RequiredSkills
INSERT INTO [RequiredSkills] ([RequiredSkillsId], [TournamentId]) VALUES ('1159DCDC-E371-4F55-B387-25A6FA99D8CB', '1DEA34BC-451C-4CD6-9063-E8076D218656');
INSERT INTO [RequiredSkills] ([RequiredSkillsId], [TournamentId]) VALUES ('2CAA240E-0A61-4103-BEC3-FE44B66EFECE', '640F6843-C063-491F-9EBB-EFE1B57394A4');

-- Enrollments
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('0206F848-FB6D-401A-B21C-F2A1349D3174', '60599712-9892-464A-8377-FF3F3D5CF1BE', '640F6843-C063-491F-9EBB-EFE1B57394A4', '2026-10-06T01:39:09.9988575', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('DF6882CF-2A88-460E-91A5-55FF02517E49', '70570C6F-DE71-4263-BEF0-67AE6BC49F20', '640F6843-C063-491F-9EBB-EFE1B57394A4', '2026-10-06T01:39:10.0854653', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('8E75085C-3ED8-4FA5-BC1C-6B63D1867A20', 'B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '640F6843-C063-491F-9EBB-EFE1B57394A4', '2026-10-06T01:39:10.1047143', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('ACE90242-AE88-48FE-88C5-0EFD074BE8EC', '81007276-88F2-4316-B6C1-F27910ACC85A', '640F6843-C063-491F-9EBB-EFE1B57394A4', '2026-10-06T01:39:10.1311257', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('EA732908-629D-42DA-A9D9-E314D892BC8F', 'A62070BB-20DA-40DE-A9D7-82C3353FB24A', '640F6843-C063-491F-9EBB-EFE1B57394A4', '2026-10-06T01:39:10.1505941', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('85CB2B27-FFFF-40D4-AB88-ACD4174D9752', '2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', '640F6843-C063-491F-9EBB-EFE1B57394A4', '2026-10-06T01:39:10.1760874', 1);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('5B98C9F0-6146-4E21-8D08-EE8C84BA96A3', '81007276-88F2-4316-B6C1-F27910ACC85A', '1DEA34BC-451C-4CD6-9063-E8076D218656', '2026-10-06T01:39:10.2286218', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('DB6FFEDD-F9C4-4D41-904D-DFE007FA3A88', '463D3BE8-B060-4F7B-97C2-F0C157F6852F', '1DEA34BC-451C-4CD6-9063-E8076D218656', '2026-10-06T01:39:10.2492454', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('D5883E20-7ABE-45E0-A91E-29040185C2CA', 'A62070BB-20DA-40DE-A9D7-82C3353FB24A', '1DEA34BC-451C-4CD6-9063-E8076D218656', '2026-10-06T01:39:10.2680168', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('A70F16A5-476D-487E-987C-32F3297EE9E1', '2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', '1DEA34BC-451C-4CD6-9063-E8076D218656', '2026-10-06T01:39:10.2873211', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('8A645704-4990-412E-95D2-5DC7467DC548', '60599712-9892-464A-8377-FF3F3D5CF1BE', '9E5BD9F2-4111-4232-8824-504856DACF7F', '2026-10-06T01:39:10.3063026', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('CF3A133E-767C-4998-BF0C-0F3606935333', '70570C6F-DE71-4263-BEF0-67AE6BC49F20', '9E5BD9F2-4111-4232-8824-504856DACF7F', '2026-10-06T01:39:10.3322401', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('75CA7BB3-72D3-43E8-83A9-1983E854D5E0', 'B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '9E5BD9F2-4111-4232-8824-504856DACF7F', '2026-10-06T01:39:10.3518307', 2);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('577E96D3-0865-42E3-A3F8-E577D2CC0BBF', '0554AB96-8506-45A8-9CD3-882131A6AAC3', '9E5BD9F2-4111-4232-8824-504856DACF7F', '2026-10-06T01:39:10.3733792', 0);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('961F93FC-C5EE-4BCD-9004-31C91CA8CA70', '0554AB96-8506-45A8-9CD3-882131A6AAC3', 'E2BF4037-067B-4FA9-BBBF-B0CF36F4B075', '2026-10-06T01:39:10.3943801', 1);
INSERT INTO [Enrollments] ([Id], [PlayerId], [TournamentId], [RegisteredAt], [Status]) VALUES ('A525FDD9-4305-47F3-8626-BC0C563C6A01', '463D3BE8-B060-4F7B-97C2-F0C157F6852F', 'E2BF4037-067B-4FA9-BBBF-B0CF36F4B075', '2026-10-06T01:39:10.4147586', 1);

-- Rounds
INSERT INTO [Rounds] ([Id], [TournamentId], [Number]) VALUES ('2448B7A9-8A10-443A-94C6-C833AD4134A7', '9E5BD9F2-4111-4232-8824-504856DACF7F', 1);
INSERT INTO [Rounds] ([Id], [TournamentId], [Number]) VALUES ('E1CBA728-8A15-48DC-B790-C9C4DE015367', '9E5BD9F2-4111-4232-8824-504856DACF7F', 2);
INSERT INTO [Rounds] ([Id], [TournamentId], [Number]) VALUES ('7592D81F-AEC6-4E51-A822-F132234C7CD0', '1DEA34BC-451C-4CD6-9063-E8076D218656', 1);

-- Battles
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('3A2B587D-18E4-46A9-AF20-0F89229A1723', '2448B7A9-8A10-443A-94C6-C833AD4134A7', '60599712-9892-464A-8377-FF3F3D5CF1BE', '70570C6F-DE71-4263-BEF0-67AE6BC49F20', '70570C6F-DE71-4263-BEF0-67AE6BC49F20', NULL, 2, '70570C6F-DE71-4263-BEF0-67AE6BC49F20', N'Resuelta por el organizador luego de un abandono del rival.', -16, 16);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('F0D1F8DF-A3AD-4344-9242-2DE4AA9FC012', '2448B7A9-8A10-443A-94C6-C833AD4134A7', '0554AB96-8506-45A8-9CD3-882131A6AAC3', 'B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '0554AB96-8506-45A8-9CD3-882131A6AAC3', NULL, 2, '0554AB96-8506-45A8-9CD3-882131A6AAC3', N'Victoria clara en la fase de arbitraje, mejor uso de las habilidades.', 16, -16);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('78170254-BDB6-431E-9367-CB363A7DB81C', 'E1CBA728-8A15-48DC-B790-C9C4DE015367', '0554AB96-8506-45A8-9CD3-882131A6AAC3', '70570C6F-DE71-4263-BEF0-67AE6BC49F20', '0554AB96-8506-45A8-9CD3-882131A6AAC3', NULL, 2, '0554AB96-8506-45A8-9CD3-882131A6AAC3', N'La final se definio por mejor secuencia de habilidades lanzadas.', 16, -16);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('4C80D1AE-CC3F-4374-B1FE-61AC7215BB42', '7592D81F-AEC6-4E51-A822-F132234C7CD0', '2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', 'A62070BB-20DA-40DE-A9D7-82C3353FB24A', '2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', NULL, 1, NULL, NULL, NULL, NULL);
INSERT INTO [Battles] ([Id], [RoundId], [PlayerAId], [PlayerBId], [StartingPlayerId], [CurrentPlayerId], [Status], [WinnerId], [Comment], [EloChangePlayerA], [EloChangePlayerB]) VALUES ('30031BD3-CC69-45C8-AB18-B4A894C270EF', '7592D81F-AEC6-4E51-A822-F132234C7CD0', '463D3BE8-B060-4F7B-97C2-F0C157F6852F', '81007276-88F2-4316-B6C1-F27910ACC85A', '81007276-88F2-4316-B6C1-F27910ACC85A', NULL, 2, '463D3BE8-B060-4F7B-97C2-F0C157F6852F', N'Resuelta por el organizador tras la incomparecencia del rival.', 16, -16);

-- SkillLaunches
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('F783F9CE-1C13-4DE3-9764-31F9F00A5236', '3A2B587D-18E4-46A9-AF20-0F89229A1723', 1, '70570C6F-DE71-4263-BEF0-67AE6BC49F20', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', '2026-10-06T01:39:11.1895601');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('D27B26F1-2CBE-4719-9D98-3B36601292D1', '3A2B587D-18E4-46A9-AF20-0F89229A1723', 2, '60599712-9892-464A-8377-FF3F3D5CF1BE', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', '2026-10-06T01:39:11.2093576');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('797CC98D-A203-4146-AD7F-004CA029F56C', '3A2B587D-18E4-46A9-AF20-0F89229A1723', 3, '70570C6F-DE71-4263-BEF0-67AE6BC49F20', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', '2026-10-06T01:39:11.2272249');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('32AD5FAC-CCE2-4195-8319-04648C735725', 'F0D1F8DF-A3AD-4344-9242-2DE4AA9FC012', 1, '0554AB96-8506-45A8-9CD3-882131A6AAC3', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', '2026-10-06T01:39:10.9973344');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('CA041DC3-5766-4D77-9C25-B08FFD6484F6', 'F0D1F8DF-A3AD-4344-9242-2DE4AA9FC012', 2, 'B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', '2026-10-06T01:39:11.0172950');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('73D4A29E-8581-4849-944F-EB76BA6B20E5', 'F0D1F8DF-A3AD-4344-9242-2DE4AA9FC012', 3, '0554AB96-8506-45A8-9CD3-882131A6AAC3', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', '2026-10-06T01:39:11.0377578');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('E29595A4-2080-471C-8A20-FC445B827FA8', 'F0D1F8DF-A3AD-4344-9242-2DE4AA9FC012', 4, 'B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', '2026-10-06T01:39:11.0600072');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('F29FFFA5-6EB9-49A6-8B51-E8EA70E92556', 'F0D1F8DF-A3AD-4344-9242-2DE4AA9FC012', 5, '0554AB96-8506-45A8-9CD3-882131A6AAC3', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', '2026-10-06T01:39:11.0823641');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('95113F80-E593-4FC7-915A-F4CBA90918C7', 'F0D1F8DF-A3AD-4344-9242-2DE4AA9FC012', 6, 'B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', '2026-10-06T01:39:11.1041997');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('D88AB352-E888-4A8E-A227-F4FBF537E18F', 'F0D1F8DF-A3AD-4344-9242-2DE4AA9FC012', 7, '0554AB96-8506-45A8-9CD3-882131A6AAC3', '9411092A-EA14-4F08-8AE0-89275B66B0A4', '2026-10-06T01:39:11.1235619');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('DE1113A9-4BD3-43E4-BCBD-CD2CC491BC9F', 'F0D1F8DF-A3AD-4344-9242-2DE4AA9FC012', 8, 'B3DFED7F-C5DF-44DD-BA48-7A6A64D6E746', '9411092A-EA14-4F08-8AE0-89275B66B0A4', '2026-10-06T01:39:11.1445902');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('757CA47F-ED05-455A-A8AA-5D76D06B791A', '4C80D1AE-CC3F-4374-B1FE-61AC7215BB42', 1, '2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', '2026-10-06T01:39:10.6495988');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('5C2331F1-EF84-487D-88E1-7338BD691525', '4C80D1AE-CC3F-4374-B1FE-61AC7215BB42', 2, 'A62070BB-20DA-40DE-A9D7-82C3353FB24A', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', '2026-10-06T01:39:10.7172821');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('70189C6E-DE2C-441E-8DAC-54D86FC6BB0D', '4C80D1AE-CC3F-4374-B1FE-61AC7215BB42', 3, '2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', '2026-10-06T01:39:10.7405814');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('93A2E881-C988-4036-B0EA-38813D609D13', '4C80D1AE-CC3F-4374-B1FE-61AC7215BB42', 4, 'A62070BB-20DA-40DE-A9D7-82C3353FB24A', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', '2026-10-06T01:39:10.7609701');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('0C8C8CBA-986E-4B81-8254-DFB53BFE406A', '4C80D1AE-CC3F-4374-B1FE-61AC7215BB42', 5, '2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', '2026-10-06T01:39:10.7805939');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('F69435C2-024E-4C3C-89C9-1ACB5AE1F2C8', '4C80D1AE-CC3F-4374-B1FE-61AC7215BB42', 6, 'A62070BB-20DA-40DE-A9D7-82C3353FB24A', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', '2026-10-06T01:39:10.8002077');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('27CB00B3-6949-494D-8EAA-F77F32713F57', '4C80D1AE-CC3F-4374-B1FE-61AC7215BB42', 7, '2A23BE92-51FF-4BDB-9450-B25B0CAE5DAD', '9411092A-EA14-4F08-8AE0-89275B66B0A4', '2026-10-06T01:39:10.8222111');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('9134DF4A-2EB0-40BE-BD8C-56EED8B08352', '4C80D1AE-CC3F-4374-B1FE-61AC7215BB42', 8, 'A62070BB-20DA-40DE-A9D7-82C3353FB24A', '9411092A-EA14-4F08-8AE0-89275B66B0A4', '2026-10-06T01:39:10.8430560');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('74EC3963-4715-4D3A-A698-D08166CA84DC', '78170254-BDB6-431E-9367-CB363A7DB81C', 1, '0554AB96-8506-45A8-9CD3-882131A6AAC3', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', '2026-10-06T01:39:11.3019760');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('3B057A0F-AC65-4D90-994E-E3D7C2AC5AE3', '78170254-BDB6-431E-9367-CB363A7DB81C', 2, '70570C6F-DE71-4263-BEF0-67AE6BC49F20', '2CAA240E-0A61-4103-BEC3-FE44B66EFECE', '2026-10-06T01:39:11.3217409');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('7CF3FC70-06D8-41B6-B304-6400EAC0A8BF', '78170254-BDB6-431E-9367-CB363A7DB81C', 3, '0554AB96-8506-45A8-9CD3-882131A6AAC3', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', '2026-10-06T01:39:11.3520546');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('3B86E49D-B82E-47E1-9CEC-D164057BC717', '78170254-BDB6-431E-9367-CB363A7DB81C', 4, '70570C6F-DE71-4263-BEF0-67AE6BC49F20', 'C51B652C-22B3-44B2-AE1E-E5AF8B6EA57C', '2026-10-06T01:39:11.3722612');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('675A8D72-5644-4A9F-9C10-9FBC06F40A4D', '78170254-BDB6-431E-9367-CB363A7DB81C', 5, '0554AB96-8506-45A8-9CD3-882131A6AAC3', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', '2026-10-06T01:39:11.3939123');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('09F0219D-1507-43ED-A26D-E54FE630135A', '78170254-BDB6-431E-9367-CB363A7DB81C', 6, '70570C6F-DE71-4263-BEF0-67AE6BC49F20', '1159DCDC-E371-4F55-B387-25A6FA99D8CB', '2026-10-06T01:39:11.4177787');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('723520D4-44CA-46E9-8E63-C324142794DD', '78170254-BDB6-431E-9367-CB363A7DB81C', 7, '0554AB96-8506-45A8-9CD3-882131A6AAC3', '9411092A-EA14-4F08-8AE0-89275B66B0A4', '2026-10-06T01:39:11.4393912');
INSERT INTO [SkillLaunches] ([Id], [BattleId], [TurnNumber], [PlayerId], [SkillId], [LaunchedAt]) VALUES ('0DB56AD1-4614-4B9C-94D3-3ABC65916E3E', '78170254-BDB6-431E-9367-CB363A7DB81C', 8, '70570C6F-DE71-4263-BEF0-67AE6BC49F20', '9411092A-EA14-4F08-8AE0-89275B66B0A4', '2026-10-06T01:39:11.4629985');

COMMIT TRANSACTION;
END;
GO
