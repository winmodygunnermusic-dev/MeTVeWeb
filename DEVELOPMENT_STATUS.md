# Development Status — MeTVeWeb

Updated: 2026-12-25

## Implemented in this update

- Removed the duplicate global `Channel` class declaration that prevented App_Code compilation.
- Consolidated channel reads and inserts through `MeTVeRepository`.
- Added the missing `IsNostalgiaMode` model/schema field used by channel queries and inserts.
- Added an idempotent migration for existing databases and a unique channel-name index.
- Channel creation now validates field lengths and allowed source types.
- Channel creation now uses parameterized SQL, a serializable transaction, duplicate-name locking, and returns the inserted identity only after commit.
- Admin PageMethods and the ASMX channel service now share the same persistence method.
- Channel lookup uses a typed integer parameter.
- Browser notifications use textContent/innerText instead of innerHTML.
- Removed the explicit IIS WebSocket-disable setting; the application continues to use HTTP/PageMethods and does not require WebSockets.

## Files created or modified

- Added: `App_Data/migrations/002_ChannelPersistenceFix.sql`
- Modified: `App_Data/schema.sql`
- Modified: `App_Code/Models.cs`
- Modified: `App_Code/MeTVeRepository.cs`
- Modified: `App_Code/ChannelRepository.cs`
- Modified: `App_Code/ChannelService.cs`
- Modified: `Admin/Channels.aspx`
- Modified: `Scripts/metve-legacy.js`
- Modified: `Web.config`
- Modified: `README.md`

## Incomplete / not verified

- No Windows .NET Framework 4.x compilation or IIS runtime test was available.
- SQL Server migration and end-to-end channel creation were not executed in this environment.
- Authentication, authorization, CSRF defenses, media upload, FFmpeg, automated playout, and production streaming remain separate incomplete work.
- The legacy MDF/SQL Express connection string still requires environment-specific validation.

## Verification performed

- Static inspection identified the duplicate type declaration and the mismatch between the Channels table and repository column list.
- Static review confirmed the page method, ASMX service, and channel repository now route through one transactional insert method.
- Runtime build, database migration, and persistence-after-restart tests remain pending.
