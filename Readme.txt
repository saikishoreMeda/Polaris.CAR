
TicketSystem PostgreSQL configuration

The application uses Database:DBUrl in TicketSystem/appsettings.json. The
default connection targets localhost, database CarIndidentDB and user postgres.
No password is stored in the repository. To configure the full connection
string locally without saving it in shell history, run from TicketSystem/:

  read -r -s -p "PostgreSQL connection string: " DB_URL; echo
  dotnet user-secrets set "Database:DBUrl" "$DB_URL"
  unset DB_URL

Enter an Npgsql connection string including the password, for example
Host=localhost;Database=CarIndidentDB;Username=postgres;Password=<password>.
Use the correct PostgreSQL username if it differs. User secrets apply in the
Development environment. Other environments can provide Database__DBUrl as
an environment variable or use an appropriate secrets provider.

At startup the application connects to PostgreSQL and applies any pending EF
Core migrations before accepting requests. EF compares the migrations in the
application with its migration history table; it does not detect manual schema
changes. If the database does not exist, the PostgreSQL user needs permission to
create it. Otherwise, create it beforehand. Startup fails if the connection or
migration fails.

Authentication

Generate and store a random JWT signing key locally from TicketSystem/:

  dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)"

Run this only if a key has not already been set; replacing it invalidates
existing tokens. The app validates this key at startup. User secrets are
loaded in Development, including the http launch profile:

  dotnet run --launch-profile http

Keep the key private and use a separate secrets provider in other environments.
Jwt:Issuer and Jwt:Audience can be configured in appsettings or environment
variables.

Registration requires a role name: Initiator, Owner, or Approver (case-sensitive).
The role migration adds these roles if missing, without replacing existing roles.
Registration returns 503 if the selected database role is missing or duplicated.
Rolling back the role migration leaves the role rows in place because they may
have existed beforehand or be referenced by users. Registration:DefaultRoleId
is no longer used.

Public registration allows anyone to select any of the three roles. Do not rely
on these role assignments for privileged authorization without restricting who
can select Owner or Approver.

POST /api/login/register stores a bcrypt hash, and POST /api/login verifies
the password and returns a one-hour JWT. Use it as a Bearer token to access
GET /api/login/users/{id}; accounts can access only their own details.
Emails are matched case-sensitively. Passwords must be at most 72 UTF-8 bytes.
Registration requires at least eight characters.

The unique email migration fails if existing users have duplicate email values;
resolve duplicates before startup. The migration does not convert plaintext
passwords. Existing plaintext passwords must be reset before users can log in.
Protect login and registration with rate limiting and HTTPS in deployment.
