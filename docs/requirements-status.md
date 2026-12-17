# Gjendja e kërkesave BarberOS

Ky audit krahason implementimin aktual me numrat 01–100 në `Kerkesat-BarberShop.docx`. “E përmbushur” do të thotë se funksioni bazë është i përdorshëm në aplikacion; “Pjesërisht” do të thotë se ka një pjesë të funksionit, por mungon një pjesë e rëndësishme; “Mungon” do të thotë se nuk ka implementim të përdorshëm. Ndarja nuk nënkupton pajtueshmëri ligjore apo gatishmëri për prodhim. Auditimi i kodit dhe ndërfaqes aktuale konfirmon **82 të përmbushura, 5 pjesërisht dhe 13 që mungojnë** (**84.5%** me gjysmë-pikë për secilën të pjesshme).

| Fusha | E përmbushur | Pjesërisht | Mungon |
|---|---|---|---|
| A. Llogaritë dhe organizimi (01–10) | 01, 02, 04, 05, 06, 07, 08, 10 | 03, 09 | — |
| B. Rezervimet dhe kalendari (11–25) | 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25 | — | — |
| C. Shërbimet dhe çmimet (26–32) | 26, 27, 28, 29, 30, 31, 32 | — | — |
| D. Klientët dhe komunikimi (33–42) | 33, 34, 35, 36, 37, 42 | — | 38, 39, 40, 41 |
| E. Berberët, stafi dhe komisionet (43–50) | 43, 44, 45, 46, 47, 48, 49, 50 | — | — |
| F. Arka, shitjet dhe fiskalizimi (51–62) | 51, 52, 53, 54, 55, 56, 57, 58, 59 | — | 60, 61, 62 |
| G. Stoku dhe furnizimet (63–70) | 63, 64, 65, 66, 67, 68, 69, 70 | — | — |
| H. Raportet dhe financat (71–80) | 71, 72, 73, 74, 75, 76, 77, 78, 79, 80 | — | — |
| I. SaaS dhe administrimi (81–90) | 87, 88, 89, 90 | — | 81, 82, 83, 84, 85, 86 |
| J. Siguria dhe besueshmëria (91–100) | 92, 93, 94, 95, 97, 99, 100 | 91, 96, 98 | — |

## Pse janë të pjesshme dhe çfarë mungon

- **09:** ndërfaqja është vetëm në shqip; lokalizimi në gjuhë të tjera nuk është shtuar.
- **03:** pronari mund t'ua rivendosë fjalëkalimin llogarive të stafit, ndërsa administratori i platformës mund ta rivendosë atë të pronarit; nuk ka vetë-shërbim për rikuperim përmes email-it.
- **91:** u shtua shembull Nginx për TLS dhe konfigurim i sigurt i forwarded headers me proxy të besuar, por certifikatë/domain/publikim real nuk janë konfiguruar ose testuar.
- **98:** u provua me PostgreSQL rezervimi që pengon ripërdorimin e slotit dhe u testuan validimi i pagesës së ndarë dhe refuzimi i shumës së pasaktë; ende mungon test i automatizuar i garës së njëkohshme kundër DB-së dhe dështimeve të procesimit të pagesës.
- **96:** API-ja regjistron gabimet e papritura në log dhe ofron kontroll shëndeti, por nuk është lidhur me shërbim të dedikuar për monitorim/alertim të gabimeve.

Kërkesat që ende nuk kanë implementim të përdorshëm janë: **38–41** njoftimet automatike (kujtesa, konfirmim/anulim, email dhe SMS/WhatsApp); **60–62** fiskalizimi dhe cikli zyrtar i përgjigjeve; **81–86** abonimet, planet, provat, pagesat, njoftimet dhe ndryshimi/anulimi i planit.

Përfundimi i kërkesave të mësipërme kërkon ofrues dhe kredenciale për email/SMS dhe domain/certifikatë TLS. Kërkesat 60–62 për fiskalizim zyrtar mbeten të papërmbushura me zgjedhje të vetëdijshme: pronari kërkoi të mos integrohet kupon fiskal; ndarja e brendshme e DDV-së nuk zëvendëson atë. Abonimet/planet nuk janë implementuar, sipas vendimit që pagesat SaaS të mbeten manuale jashtë aplikacionit dhe të mos ketë plane apo pagesa online. Nuk janë shpikur integrime apo sjellje që mund të ndikojnë pagesa, të dhëna personale ose pajtueshmëri ligjore.

## Funksione të shtuara në iterimin e fundit

- Kalendari mbështet pamje ditore, javore dhe mujore me zgjedhje/navigim date.
- Termini mund të ndryshohet nga kalendari; API-ja verifikon tenant-in, elementet aktive dhe përplasjet në transaksion serializues. Terminet e përfunduara nuk ndryshohen.
- Vizitat pa rezervim paraprak krijojnë klientin dhe terminin në një transaksion, pa dhënë pëlqim promocional.
- Berberët mund të aktivizohen/çaktivizohen dhe ata joaktivë nuk ofrohen për rezervime të reja.
- Orari javor individual dhe pushimet e stafit kufizojnë rezervimet; pronari mund të përcaktojë kohë shtesë mes termineve.
- Lista e pritjes ruan klientin, shërbimin dhe berberin e preferuar sipas organizatës; menaxheri/pronari mund t'i shtojë dhe t'i heqë hyrjet. Nuk dërgon njoftime automatike dhe nuk cakton vetë termin.
- Profili i klientit shfaq historinë e termineve të tij në organizatën përkatëse.
- Raportet e qarkullimit kanë periudhë ditore/javore/mujore, përmbledhje sipas Cash/Kartelë dhe eksport CSV; llogaritja e datave bëhet në zonën kohore të organizatës.
- Profili i organizatës lejon pronarin të ruajë emrin, adresën dhe URL-në e logos; rolet jo-pronare shohin detajet pa mundësi ndryshimi.
- Pronari mund të çaktivizojë/riaktivizojë llogaritë e stafit; hyrja kontrollohet ndaj gjendjes aktive të llogarisë.
- Profili i klientit ruan shënime dhe berberin e preferuar; kartela e ekipit shfaq specialitetet e berberit.
- Shitjet lidhen me një shërbim ose produkt, kanë sasi dhe metodë pagese; shitja e produktit ul stokun dhe regjistron lëvizje në të njëjtin transaksion.
- Katalogu i produkteve mbështet SKU unike për organizatë, çmim, sasi dhe prag stoku të ulët; stoku mund të korrigjohet me arsye dhe historiku i lëvizjeve shfaqet në UI.
- Furnitorët dhe blerjet regjistrohen në ndërfaqe dhe API; çdo blerje e shton stokun dhe krijon lëvizje inventari.
- Pronari përcakton orarin javor të berberhanes; lidhja publike `/book/{organizationId}` paraqet shërbimet/berberët aktivë, llogarit intervale 15-minutëshe pa përplasje në zonën kohore lokale, dhe krijon rezervime në pritje pa pëlqim marketingu. Endpoint-et publike kufizohen në 30 kërkesa/minutë për IP.
- Kopjet automatike PostgreSQL krijohen çdo ditë; rikthimi nga kopja u provua në databazë të re me 11 tabela, pa prekur databazën origjinale (#94–95). U shtua shembull Nginx me TLS dhe konfigurim `ForwardedHeaders:KnownProxies`, por nuk ka certifikatë/domain të përdoruesit për të bërë publikim real (#91).
- Raportet paraqesin të ardhurat sipas shërbimit/berberit, performancën e ekipit, produktet më të shitura dhe krahasimin me periudhën paraardhëse.
- Raporti paraqet edhe fitimin e vlerësuar si qarkullim minus shpenzime dhe blerje inventari; nuk është llogaritje kontabël e fitimit neto.
- Shitjet mund të regjistrohen me pagesë cash, kartelë ose të ndarë; arka hapet/mbyllet me gjendjen e pritur, shitjet e lidhura dhe shpenzimet cash. Shpenzimet cash kërkojnë arkë të hapur.
- Pronari/menaxheri mund të regjistrojë rimbursim të plotë vetëm për shitje cash, me arsye të detyrueshme dhe arkë të hapur. Rimbursimi regjistrohet si dalje cash, nuk mund të përsëritet, ruhet në audit/eksport dhe zbritet nga raportet në datën kur u krye. Rimbursimi financiar nuk e rikthen automatikisht produktin në stok; kthimi fizik kërkon korrigjim të veçantë të inventarit. Pagesat me kartelë dhe rimbursimet e pjesshme nuk mbështeten.
- Pronari mund të eksportojë organizatën në ZIP me CSV për profilin, llogaritë pa fjalëkalime, shërbimet, berberët, orarin, klientët, terminet, listën e pritjes, shitjet, rimbursimet, shpenzimet, produktet, lëvizjet e stokut dhe sesionet e arkës.
- Pronari mund ta ndryshojë emrin e kompanisë që paraqitet në identitetin e aplikacionit; parazgjedhja është AmBerTech dhe vlera bartet te degët e së njëjtës kompani. UI-ja përdor tani paletë të kuqe/bardhë me sipërfaqe moderne për POS; kjo është përmirësim vizual dhe nuk shton kërkesë funksionale në numërim.
- Veprimet e krijimit/ndryshimit/fshirjes nga pronari dhe menaxheri ruhen si regjistër auditimi për degën; API-ja shfaq 100 ngjarjet e fundit te cilësimet, ndërsa eksporti përfshin të gjithë regjistrin. Regjistrohen vetëm lloji i veprimit dhe identifikuesit, jo përmbajtja e formularëve.
- Administratori i platformës mund të shohë organizatat, t'i aktivizojë/pezullojë dhe të caktojë skadimin e qasjes. Paneli kërkon një email administratori dhe sekret lokal prej të paktën 32 karakteresh; pagesat mbeten manuale jashtë aplikacionit. Ky mbulon kërkesën 87, por nuk zbaton planet, provat, rinovimet, pagesat apo ndryshimin/anulimin e abonimit (81–86).
- Paneli qendror AmBerTech numëron organizatat aktive, berberët dhe llogaritë e përdoruesve, si dhe tregon numrat për secilën organizatë. Nuk shfaq shitjet/qarkullimin e organizatave të klientëve; pronari i secilës berberhane i sheh raportet ditore/mujore dhe performancën sipas berberit në panelin e vet.
- Pronari/menaxheri mund të dërgojë kërkesë teknike nga **Mbështetja**; administratori i platformës mund ta kalojë në pritje/në proces/të zgjidhur dhe t'i kthejë përgjigje. Kërkesa 90 mbështet komunikimin brenda aplikacionit; njoftimet me email nuk dërgohen.
- Pronari mund t'ua rivendosë fjalëkalimin llogarive jo-pronare nga **Ekipi**; administratori i platformës mund të rivendosë fjalëkalimin e pronarit me çelësin administrativ. Fjalëkalimet vazhdojnë të ruhen me hash të sigurt dhe rivendosja i bën të pavlefshme sesionet ekzistuese të llogarisë. Nuk ka rikuperim vetë-shërbyes me email, prandaj kërkesa 03 llogaritet pjesërisht.
- Profili i organizatës ruan normën standarde të DDV-së; shitjet e reja ruajnë shumën bruto, neto dhe DDV-në e nxjerrë nga çmimi përfundimtar, ndërsa shitjet e vjetra eksportohen me DDV 0 dhe bazën e barabartë me shumën e tyre. Parazgjedhja është 18% për Kosovë/Maqedoni të Veriut dhe 20% për Shqipëri. Kjo nuk është fiskalizim zyrtar dhe nuk trajton normat e reduktuara ose përjashtimet; prandaj kërkesat 60–62 mbeten të papërmbushura.
- Pronari përcakton normën e komisionit për berber; çdo shitje e re e shërbimit/paketës ruan normën dhe komisionin e llogaritur mbi shumën neto pas zbritjes, para DDV-së. Raporti i performancës dhe eksporti përfshijnë komisionin; ndryshimi i normës nuk ndryshon shitjet historike.
- Shitja mund të regjistrojë bakshish dhe marrësin; bakshishi paraqitet veçmas në performancën e ekipit dhe eksport, nuk përfshihet në qarkullim/DDV/arkë dhe nuk hiqet kur shitja e lidhur rimbursohet, sepse supozohet se i është dhënë direkt berberit.
- Pronari mund të regjistrojë pagesë për berber me para në dorë ose kartelë; pagesa lidhet me berberin dhe përdoruesin që e regjistroi, krijon shpenzim në të njëjtin transaksion dhe pagesa cash kërkon arkë të hapur e regjistrohet në të. Historiku i fundit shfaqet te **Komisionet**; eksporti përfshin pagesat. Kjo është regjistrim pagese, jo llogaritje automatike e pagës/komisionit të papaguar.
- `/health` verifikon lidhjen me PostgreSQL, uptime-in dhe kohën mesatare të përgjigjes; Docker Compose kontrollon periodikisht shëndetin e aplikacionit dhe shënon kontejnerin jo të shëndetshëm kur kontrolli dështon.

## Gjendja e paketimit

U shtua nisja lokale me Docker Compose, shërbimi i UI-së nga API-ja dhe skripti që krijon dosje imazhesh për kopjim në USB. Në iterimet e mëparshme u provua backup-i dhe rikthimi në databazë të re `barberos_restore_*` pa prekur databazën origjinale. Kopjet automatike janë ditore me mbajtje 14-ditore dhe nuk janë të enkriptuara. Paketa Windows/USB nuk përfshin instalues .exe të nënshkruar, përditësime, licencim shitjeje, TLS të prodhimit, fiskalizim të autorizuar ose abonime SaaS. Numërojeni paketimin si lehtësi lokale, jo si përmbushje të kërkesave komerciale. Provat e mëparshme nuk zëvendësojnë testet e prodhimit.
