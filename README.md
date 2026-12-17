# BarberOS

BarberOS është aplikacion responsive për menaxhimin e berberhaneve: React/TypeScript, API modulare ASP.NET Core dhe PostgreSQL. Ndërfaqja shërbehet nga API-ja në paketën lokale, ndaj përdoruesit nuk u duhen Node.js ose .NET SDK.

## Çfarë përfshihet

- Regjistrimi i organizatës, kyçja/çkyçja, hashimi i fjalëkalimeve dhe sesionet me cookie të mbrojtur.
- Rolet pronar, menaxher dhe berber me autorizim në API; pronari mund të krijojë dhe çaktivizojë llogari stafi, ndërsa berberët mund të aktivizohen/çaktivizohen.
- Rivendosje e asistuar e fjalëkalimeve: pronari mund të ndryshojë fjalëkalimin e stafit, ndërsa administratori i platformës mund të ndihmojë pronarin; sesionet e vjetra të llogarisë mbyllen pas rivendosjes.
- Shërbime, berberë, klientë, termine, shitje dhe raporte të kufizuara sipas organizatës.
- Kalendari ditor/javor/mujor, ndryshimi i termineve, regjistrimi i vizitave pa rezervim paraprak dhe kontrolli i përplasjeve me transaksione PostgreSQL `SERIALIZABLE`.
- Orari individual dhe pushimet e berberëve, koha shtesë mes termineve dhe lista e pritjes së klientëve.
- Rezervim publik nga linku i organizatës, orar javor i zgjedhur nga pronari, shfaqje e termineve të lira dhe kërkesa për rezervim në pritje të konfirmimit.
- Katalog produktesh me SKU, prag stoku të ulët, korrigjime dhe histori lëvizjesh; regjistrim furnitorësh/blerjesh dhe shitje që përditësojnë stokun në transaksion.
- Evidencimi i brendshëm i shitjeve të lidhura me shërbim ose produkt, me para në dorë ose kartelë, dhe paneli me të ardhurat e 7 ditëve.
- Historia e vizitave, shënime dhe berber i preferuar për klientët; specialitete për berberët.
- Raportet ditore/javore/mujore me ndarje sipas mënyrës së pagesës dhe eksport CSV.
- Raporte të të ardhurave sipas shërbimit/berberit, performancës së ekipit, produkteve më të shitura dhe krahasim periudhash.
- Pagesa cash/kartelë/të ndara, regjistrimi i shpenzimeve dhe hapje/mbyllje e arkës me rakordim të gjendjes së pritur.
- Norma dhe llogaritja e komisionit për berber, bakshishe të raportuara veçmas, dhe regjistrim i pagesave të stafit me pasqyrim në shpenzime/arkë.
- Eksport ZIP i të dhënave të organizatës në CSV; vetëm pronari mund ta shkarkojë dhe eksporti nuk përmban hash-et e fjalëkalimeve. Përfshihet edhe regjistri minimal i veprimeve administrative.
- Kontroll `/health` i aplikacionit dhe PostgreSQL, uptime/latency dhe Docker healthcheck periodik.
- Profili i organizatës me adresë dhe logo; orari publik konfigurohet nga pronari.
- Zgjedhja e shtetit/monedhës për Kosovë, Shqipëri dhe Maqedoni të Veriut; raportimi ditor përdor zonën përkatëse kohore.
- Ndërfaqe responsive në shqip për panelin, kalendarin, historinë e klientëve, shërbimet, ekipin, shitjet, raportet sipas periudhës dhe cilësimet.
- Identitet vizual i rifreskuar me ngjyrat e AmBerTech (e kuqe/bardhë), paraqitje moderne të përshtatur për POS berberhaneje, dhe emër kompanie të vendosshëm nga cilësimet e pronarit.
- Paneli qendror AmBerTech numëron organizatat aktive, berberët dhe llogaritë e përdoruesve për secilin klient; qarkullimi mujor dhe performanca sipas berberit mbeten të dukshme vetëm brenda organizatës përkatëse.
- Kufizim i kërkesave të kyçjes/regjistrimit, mbrojtje anti-CSRF dhe endpoint i gjendjes në `/health`.
- Migrim fillestar i PostgreSQL dhe teste automatike për rregullat kritike të konflikteve të termineve.

## Nisja lokale

Kërkohen .NET 10 SDK, Node.js 20+ dhe Docker me Docker Compose.

Për ta hapur versionin e plotë lokal në Windows me Docker Desktop, klikoni dy herë `Hap-BarberOS.cmd`. Për ta ndalur përdorni `Ndalo-BarberOS.cmd`; ndalja nuk i fshin të dhënat. Aplikacioni hapet te `http://localhost:5173`.

Për zhvillim me frontend-in Vite:

   ```powershell
   docker compose up -d db
   dotnet run --project src\BarberOS.Api --launch-profile http
   Set-Location client
   npm install
   npm run dev
   ```

Hapni URL-në e Vite që shfaqet në terminal dhe krijoni organizatën.

## Paketimi për Windows dhe USB

1. Instaloni Docker Desktop me WSL 2 dhe sigurohuni që është nisur. Nëse WSL mungon, hapni PowerShell si Administrator, ekzekutoni `wsl --install` dhe rinisni kompjuterin kur Windows-i ta kërkojë.
2. Krijoni paketën me `powershell -ExecutionPolicy Bypass -File .\scripts\package-windows.ps1`.
3. Kopjoni dosjen e krijuar `release\BarberOS-windows-<data>` në USB dhe në kompjuterin tjetër.
4. Në kompjuterin ku do të përdoret aplikacioni, instaloni Docker Desktop dhe klikoni `Hap-BarberOS.cmd` brenda dosjes së paketës. Herën e parë imazhet ngarkohen nga paketa dhe databaza inicializohet; më pas hapet `http://localhost:5173`. Në Edge mund ta instaloni si dritare aplikacioni nga menyja **Apps > Install this site as an app**.
5. Klikoni `Ndalo-BarberOS.cmd` për ta ndalur. Paketa krijon kopje rezervë PostgreSQL çdo ditë te `backups\` dhe mban 14 ditët e fundit; kopjet nuk janë të enkriptuara, ndaj mbrojini dhe kopjojini jashtë kompjuterit.
6. Për të ushtruar rikthimin pa rrezikuar databazën origjinale, përdorni `.\scripts\restore-postgres.ps1 -BackupPath .\backups\<kopja>.dump -TargetDatabase barberos_restore_prove1`. Skripti krijon vetëm një databazë të re `barberos_restore_*`, verifikon arkivin dhe numrin e tabelave, dhe nuk fshin databaza. Testojeni aplikacionin me databazën e rikthyer veçmas; çdo pastrim i saj bëhet manualisht pasi ta verifikoni.

Paketimi përmban imazhet e aplikacionit dhe PostgreSQL, por Docker Desktop mbetet parakusht dhe dosja e databazës ruhet lokalisht në kompjuterin ku niset. Compose ruan çelësat e cookie-ve ASP.NET në volumin `barberos-data-protection`, veçmas nga kopjet rezervë të PostgreSQL, që sesionet të mbijetojnë rindërtimin e kontejnerit. Kjo është paketë për demonstrim/instalim lokal, jo installer .exe ose konfigurim gati për shitje në Steam. Për përdorim komercial duhen veçmas nënshkrimi i kodit, licencimi/instalimi i përshtatshëm, përditësimet dhe migrimi i sigurt i të dhënave. Kompozimi lokal përdor HTTP vetëm në `localhost` dhe fjalëkalim demonstrues; mos e ekspozoni në rrjet ose internet.

Për konfigurim të një reverse proxy Nginx me TLS, përdorni `deploy\nginx-barberos.conf.example` si pikënisje: zëvendësoni domain-in dhe certifikatën me të dhënat tuaja. Në API konfiguroni `ForwardedHeaders__KnownProxies__0` me IP-në reale të proxy-t të besuar (mos pranoni proxy të panjohur); HTTPS/domain/certifikata nuk janë të vendosura ose verifikuara në këtë projekt.

## Gjendja kundrejt 100 kërkesave

Auditimi i kodit aktual: **82 të përmbushura, 5 pjesërisht të përmbushura, 13 të papërmbushura** (**84.5%** me gjysmë-pikë për secilën të pjesshme). Kjo është matje e mbulimit të kërkesave, jo vlerësim i gatishmërisë për shitje. Shihni [gjendjen e kërkesave](docs/requirements-status.md) për listën sipas numrit dhe kufizimet e mbetura.

Kredencialet e databazës në konfigurimin Development janë vetëm për përdorim lokal. Në mjedise të tjera vendosni `ConnectionStrings__BarberOS` jashtë kodit dhe shërbeni trafikun vetëm përmes HTTPS. Për cookie/CSRF, publikoni UI-në dhe API-në nën të njëjtin origin dhe drejtoni kërkesat `/api` te API-ja. API-ja lokale zbaton migrimet kur niset; për prodhim, zbatoni `dotnet ef database update --project src\BarberOS.Api` si hap të publikimit.

### Administratori i platformës

Paneli **Administrimi** lejon adresën administrative të konfiguruar të aktivizojë/pezullojë organizata dhe të caktojë datën e fundit të qasjes; faturimi dhe pagesat mbahen manualisht jashtë aplikacionit. Konfiguroni `BARBEROS_PLATFORM_ADMIN_EMAIL` me adresën e llogarisë që do të përdorë panelin dhe `BARBEROS_PLATFORM_ADMIN_KEY` me një sekret të krijuar lokalisht, së paku 32 karaktere. Mos e ruani sekretin në kod, README, apo bisedë; vendoseni si variabël mjedisi në Windows para nisjes së `Hap-BarberOS.cmd`. Ky është administrim manual i qasjes, jo abonim, plan apo pagesë online.

### Llogaritja e DDV-së

BarberOS ruan normën në profilin e organizatës dhe kopjon normën, bazën neto dhe shumën e DDV-së në çdo shitje të re. Parazgjedhjet janë 18% për Kosovë dhe Maqedoni të Veriut, 20% për Shqipëri; pronari mund ta ndryshojë normën ose ta vendosë 0. Çmimet trajtohen si shuma përfundimtare që përfshijnë tatimin. Kjo është ndarje e brendshme e shumës, jo kupon/faturë fiskale, deklaratë tatimore apo dërgim te administrata tatimore; normat e reduktuara dhe përjashtimet për kategori nuk modelohen.

## Testet dhe ndërtimi

```powershell
dotnet test tests\BarberOS.Api.Tests
dotnet build src\BarberOS.Api
Set-Location client
npm run build
```

Skripti `scripts\backup-postgres.ps1` krijon kopje manuale të databazës lokale në formatin `pg_restore`. Kopjet e planifikuara në Compose janë për instalimin lokal; testoni rikthimin dhe caktoni kopje jashtë pajisjes përpara përdorimit me të dhëna reale.

## Kufijtë e MVP-së dhe para lançimit

Ky është themel funksional, jo SaaS gati për lançim. Profili i berberit dhe llogaria e hyrjes ruhen veçmas; ftesat me email dhe rikuperimi vetë-shërbyes i llogarisë nuk janë përfshirë. Pronari mund t'ua rivendosë fjalëkalimin llogarive të stafit dhe administratori i platformës mund të rivendosë atë të pronarit. Ndërfaqja aktualisht është vetëm në shqip. Email/SMS automatike dhe abonimet mbeten për fazat pasuese. Administrimi i qasjes së organizatave është manual; nuk ka plane apo pagesa SaaS brenda aplikacionit.

Shitjet janë evidencë e brendshme manuale me ndarje të llogaritur të DDV-së. Mund të ruhet një referencë fature, por BarberOS nuk lëshon faturë/kupon fiskal, nuk lidhet me procesues pagesash dhe nuk pretendon pajtueshmëri ligjore/tatimore; sipas kërkesës së pronarit, integrimi zyrtar i fiskalizimit nuk është në fushëveprimin aktual. Backup-i manual dhe rikthimi në databazë të re u provuan në mjedisin lokal; për lançim duhen kopje të enkriptuara jashtë pajisjes, testim periodik i rikthimit, sekretet e prodhimit, HTTPS/domain real dhe migrime të kontrolluara.
