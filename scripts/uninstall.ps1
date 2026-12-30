# Removes the widget package. (The test certificate can be removed from
# Local Machine > Trusted People in certlm.msc if you no longer need it.)
Get-AppxPackage PrayerTimesWidget | Remove-AppxPackage
Write-Host 'Prayer Times widget removed.'
