# Json.NET 13.0.4 Native AOT capability profile

Official source: https://github.com/JamesNK/Newtonsoft.Json/tree/13.0.4
Commit: 4e13299d4b0ec96bd4df9954ef646bd2d1b5bf2a. License: MIT, retained in LICENSE.md.
No upstream C# source files are edited; source-manifest.json contains their SHA256 values.
The custom net11 project uses the upstream net8 feature symbols except HAVE_DYNAMIC and HAVE_ICONVERTIBLE.
These are existing upstream platform capability switches. Native AOT cannot execute those dynamic-code paths.
The application uses explicit Newtonsoft DOM contracts; it does not use dynamic member binding or JValue-to-arbitrary-DTO conversion.
This is a custom capability build, not the official NuGet binary. JSON compatibility and native execution require verification.
The public signing key is copied from the public assembly identity of the official 13.0.4 NuGet binary;
no private signing key is used, and public signing does not assert publisher authenticity.
