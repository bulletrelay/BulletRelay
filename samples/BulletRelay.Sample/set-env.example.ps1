# Copy this file to set-env.ps1 (ignored by git), fill in your values and dot-source it:
#   . .\set-env.ps1
#   dotnet run --project samples/BulletRelay.Sample
# See docs/running-the-sample.md for what each value means and how to generate the device UUID.

$env:BULLETRELAY_PHONE                = "15551234567"   # your account phone number, international format, no "+"
$env:BULLETRELAY_PASSWORD             = "<your password>"
$env:BULLETRELAY_PEER                 = "15557654321"   # the contact you want to talk to, no "+"
$env:BULLETRELAY_DEVICE_UUID          = "<16 hex chars, keep it stable>"
$env:BULLETRELAY_PUBNUB_PUBLISH_KEY   = "pub-c-<...>"
$env:BULLETRELAY_PUBNUB_SUBSCRIBE_KEY = "sub-c-<...>"
# Optional. Leave empty to use the library default.
$env:BULLETRELAY_USER_AGENT           = ""
