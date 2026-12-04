# Généré depuis ChrisTitusTech/winutil config/dns.json (MIT).
$Script:FournisseursDNS = [ordered]@{
    'Google' = @{ Primaire = '8.8.8.8'; Secondaire = '8.8.4.4'; Primaire6 = '2001:4860:4860::8888'; Secondaire6 = '2001:4860:4860::8844' }
    'Cloudflare' = @{ Primaire = '1.1.1.1'; Secondaire = '1.0.0.1'; Primaire6 = '2606:4700:4700::1111'; Secondaire6 = '2606:4700:4700::1001' }
    'Cloudflare_Malware' = @{ Primaire = '1.1.1.2'; Secondaire = '1.0.0.2'; Primaire6 = '2606:4700:4700::1112'; Secondaire6 = '2606:4700:4700::1002' }
    'Cloudflare_Malware_Adult' = @{ Primaire = '1.1.1.3'; Secondaire = '1.0.0.3'; Primaire6 = '2606:4700:4700::1113'; Secondaire6 = '2606:4700:4700::1003' }
    'Open_DNS' = @{ Primaire = '208.67.222.222'; Secondaire = '208.67.220.220'; Primaire6 = '2620:119:35::35'; Secondaire6 = '2620:119:53::53' }
    'Quad9' = @{ Primaire = '9.9.9.9'; Secondaire = '149.112.112.112'; Primaire6 = '2620:fe::fe'; Secondaire6 = '2620:fe::9' }
    'AdGuard_Ads_Trackers' = @{ Primaire = '94.140.14.14'; Secondaire = '94.140.15.15'; Primaire6 = '2a10:50c0::ad1:ff'; Secondaire6 = '2a10:50c0::ad2:ff' }
    'AdGuard_Ads_Trackers_Malware_Adult' = @{ Primaire = '94.140.14.15'; Secondaire = '94.140.15.16'; Primaire6 = '2a10:50c0::bad1:ff'; Secondaire6 = '2a10:50c0::bad2:ff' }
}
