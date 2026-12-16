# Panzió API

ASP.NET Core Web API egy panzió szobáinak, vendégeinek, foglalásainak és értékeléseinek kezelésére. Az alkalmazás .NET 10 és Entity Framework Core használatával készült, az alapértelmezett adatbázis SQLite.

## Előfeltételek

- .NET 10 SDK
- Visual Studio 2026 vagy a `dotnet` parancssori eszköz
- A projektben konfigurált `dotnet-ef` eszköz a migrációk kezeléséhez

## Az alkalmazás indítása

1. Klónozza a repositoryt, majd lépjen a projekt könyvtárába:

   ```powershell
   git clone https://github.com/SigMaZsola/Panzio.git
   cd Panzio
   ```

2. Állítsa vissza a függőségeket:

   ```powershell
   dotnet restore
   ```

3. Alkalmazza az adatbázis-migrációkat:

   ```powershell
   dotnet ef database update --project Panzio\Panzio.csproj
   ```

4. Indítsa el az alkalmazást:

   ```powershell
   dotnet run --project Panzio\Panzio.csproj
   ```

5. Fejlesztés közben a Swagger dokumentáció a konzolban megjelenő HTTPS címen, a `/swagger` útvonalon érhető el.

A projekt lefordítása migrációalkalmazás nélkül is ellenőrizhető:

```powershell
dotnet build Panzio\Panzio.csproj
```

## Üzleti szabályok

- Egy szobára ugyanarra az időszakra nem hozható létre két érvényes, nem lemondott foglalás.
- Csak aktív szoba foglalható.
- A vendégek száma nem haladhatja meg a szobatípus kapacitását.
- A foglalás teljes ára a tartózkodás éjszakáinak száma és a szobatípus éjszakánkénti ára alapján, a foglalás létrehozásakor számítódik ki.
- A foglalás állapota csak érvényes sorrendben változhat:
  - `Pending` → `Confirmed` vagy `Cancelled`
  - `Confirmed` → `CheckedIn` vagy `Cancelled`
  - `CheckedIn` → `CheckedOut`
- Lezárt vagy lemondott foglalás állapota nem módosítható.
- Foglalás csak az érkezés napja előtt mondható le.
- Értékelés csak `CheckedOut` állapotú foglalásra adható.
- Egy foglaláshoz legfeljebb egy értékelés tartozhat.
- A foglalási dátumtartomány érvényes kell legyen: a kijelentkezés dátuma későbbi az érkezés dátumánál.
- Az értékelés pontszáma 1 és 5 közötti érték lehet.
- Az üzleti szabályok megsértésekor az API érthető `ProblemDetails` választ és megfelelő HTTP státuszkódot ad.

## Végpontok rövid áttekintése

Az összes végpont az `/api` útvonal-előtagot használja.

### Vendégek – `/api/Guests`

- `GET /api/Guests` – vendégek listázása.
- `GET /api/Guests/{id}` – egy vendég lekérdezése.
- `POST /api/Guests` – új vendég létrehozása.
- `PATCH /api/Guests/{id}` – vendég adatainak módosítása.
- `DELETE /api/Guests/{id}` – vendég törlése, ha nincs hozzá foglalás.

### Szobák – `/api/Rooms`

- `GET /api/Rooms` – szobák listázása, opcionális időszak- és kapacitásszűréssel.
- `GET /api/Rooms/{id}` – egy szoba lekérdezése.
- `POST /api/Rooms` – új szoba létrehozása.
- `PATCH /api/Rooms/{id}` – szoba adatainak módosítása.
- `DELETE /api/Rooms/{id}` – szoba törlése a kapcsolódó üzleti szabályok szerint.

### Szobatípusok – `/api/RoomTypes`

- `GET /api/RoomTypes` – szobatípusok listázása.
- `GET /api/RoomTypes/{id}` – egy szobatípus lekérdezése.
- `POST /api/RoomTypes` – új szobatípus létrehozása.
- `PATCH /api/RoomTypes/{id}` – szobatípus módosítása.
- `DELETE /api/RoomTypes/{id}` – szobatípus törlése, ha nincs hozzá kapcsolódó szoba.

### Foglalások – `/api/Bookings`

- `GET /api/Bookings` – foglalások listázása lapozással, szűréssel és rendezéssel.
- `GET /api/Bookings/{id}` – egy foglalás lekérdezése.
- `GET /api/Bookings/filter` – foglalások szűrt listázása.
- `POST /api/Bookings` – új foglalás létrehozása.
- `PATCH /api/Bookings/{id}` – foglalás állapotának módosítása.
- `DELETE /api/Bookings/{id}` – függő foglalás törlése az érkezés előtt.

### Értékelések – `/api/Reviews`

- `GET /api/Reviews` – értékelések listázása.
- `GET /api/Reviews/{id}` – egy értékelés lekérdezése.
- `POST /api/Reviews` – értékelés létrehozása lezárt foglaláshoz.

## Hibakezelés

Az API a kliens által küldött adatokat validálja. A gyakori válaszok:

- `400 Bad Request` – hibás formátum vagy érvénytelen bemeneti adat.
- `404 Not Found` – nem létező erőforrás.
- `409 Conflict` – időszakütközés, duplikáció vagy tiltott állapotátmenet.
- `422 Unprocessable Entity` – üzletileg érvénytelen, de formailag helyes adat.
- `201 Created` – sikeres létrehozás.
- `204 No Content` – sikeres törlés.

A részletes hibaüzenetek `ProblemDetails` formátumban érkeznek.

Az adatbázistáblák kapcsolatia:
<img width="1424" height="766" alt="Database" src="https://github.com/user-attachments/assets/343873fb-5679-4b25-9f0c-55932500137a" />

Források:
Órai jegyzetem,
Farkas videói,
Youtube tutorialok,
ChatGPT
