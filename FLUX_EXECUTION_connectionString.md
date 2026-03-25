# Flux d'exécution après `connectionString`

## 🔍 Où va `connectionString` ?

### **Trace du flux** (ligne 37 et après)

```csharp
// LIGNE 37 : connectionString est défini
var connectionString = configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Username=postgres;Password=andreas3248;Database=jeu_point";

// ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓

// Le code SUIVANT (lignes 43-50) : Configuration du logging
services.AddLogging(builder =>
{
    builder.ClearProviders();
    builder.AddConsole();
    builder.AddDebug();
    builder.SetMinimumLevel(LogLevel.Information);
});

// ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓

// LIGNE 52-56 : C'est ICI que connectionString est UTILISÉ ! 🎯
services.AddSingleton<IGameRepository>(serviceProvider =>
    new NpgsqlGameRepository(
        connectionString,  // ← UTILISÉ ICI !
        serviceProvider.GetRequiredService<ILogger<NpgsqlGameRepository>>()));

// ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓

// LIGNE 58 : Enregistrement de MainForm
services.AddTransient<MainForm>();

// ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓ ↓
// FIN de ConfigureServices()
// Retour à Main()
```

---

## 🎯 Détail : Que se passe-t-il à la ligne 52-56 ?

```csharp
services.AddSingleton<IGameRepository>(serviceProvider =>
    new NpgsqlGameRepository(
        connectionString,  // ← C'EST CETTE VALEUR QUI EST PASSÉE !
        serviceProvider.GetRequiredService<ILogger<NpgsqlGameRepository>>()));
```

### **Étapes détaillées :**

1. **`connectionString`** (vérifié et défini à la ligne 37) est **capturé** par la lambda
2. Une **nouvelle instance** de `NpgsqlGameRepository` est créée
3. Cette classe reçoit DEUX paramètres (constructeur) :
   - ✅ **`connectionString`** → chaîne de connexion PostgreSQL
   - ✅ **`ILogger<...>`** → système de logging

---

## 🔄 Diagramme complet du flux d'exécution

```
Main()
  ├─ ApplicationConfiguration.Initialize()
  │
  ├─ BuildConfiguration()
  │    └─ retourne: IConfiguration
  │
  ├─ ConfigureServices(services, configuration)  ← NOUS SOMMES ICI
  │    │
  │    ├─ Ligne 37: connectionString = "Host=localhost;..."
  │    │
  │    ├─ Ligne 43-50: AddLogging()
  │    │
  │    ├─ Ligne 52-56: AddSingleton<IGameRepository>()  ← connectionString UTILISÉ ICI
  │    │    │
  │    │    └─ crée: new NpgsqlGameRepository(connectionString, logger)
  │    │         │
  │    │         └─ Se connecte à la BD PostgreSQL avec la connexion
  │    │
  │    └─ Ligne 58: AddTransient<MainForm>()
  │
  ├─ Ligne 23: using var serviceProvider = services.BuildServiceProvider()
  │    └─ Tous les services enregistrés sont maintenant dans serviceProvider
  │
  ├─ Ligne 25: var mainForm = serviceProvider.GetRequiredService<MainForm>()
  │    └─ Récupère MainForm (qui aura accès à IGameRepository)
  │
  └─ Ligne 26: Application.Run(mainForm)
      └─ Lance la boucle de messages WinForms
```

---

## 🗄️ Où `connectionString` va vraiment ?

### **Destination finale :**

```
connectionString (ligne 37)
       ↓
   NpgsqlGameRepository (ligne 54)
       ↓
   Constructeur de NpgsqlGameRepository
       ├─ utilise pour ouvrir connexion PostgreSQL
       ├─ stocké comme variable privée `_connectionString`
       └─ utilisé à chaque requête à la BD
```

### **Code dans NpgsqlGameRepository (vous ne voyez pas ici, mais c'est là) :**
```csharp
public class NpgsqlGameRepository : IGameRepository
{
    private readonly string _connectionString;
    
    public NpgsqlGameRepository(string connectionString, ILogger logger)
    {
        _connectionString = connectionString;  // ← Stocké ici
        _logger = logger;
    }
    
    public async Task<Game> GetGameAsync(int id)
    {
        using var connection = new NpgsqlConnection(_connectionString);  // ← Utilisé ici
        await connection.OpenAsync();
        // ... exécute des requêtes...
    }
}
```

---

## 📊 Timeline d'exécution

| Ligne | Événement |
|------|-----------|
| 15 | `Main()` démarre |
| 16 | `ApplicationConfiguration.Initialize()` |
| 18 | `configuration` est chargée (JSON + variables env) |
| 19 | `services` = nouveau `ServiceCollection` |
| 20 | **`ConfigureServices(services, configuration)` APPEL** |
| 37 | `connectionString` = `"Host=localhost;..."` |
| 43-50 | Logging enregistré |
| 52-56 | `NpgsqlGameRepository` créé avec `connectionString` |
| 58 | `MainForm` enregistré |
| 20 | **`ConfigureServices()` RETOUR** |
| 23 | `serviceProvider` construit (tous les services prêts) |
| 25 | `mainForm` récupéré du conteneur |
| 26 | Application WinForms lancée ! 🚀 |

---

## 💡 Analogie simple

```
connectionString = Code Postal pour envoyer un courrier

┌─────────────────────┐
│   Code Postal       │
│ "75001 Paris"       │
└──────────┬──────────┘
           │
           ├─→ Envoyé au NpgsqlGameRepository
           │   │
           │   └─ "Utilise ce code pour trouver la base de données"
           │
           └─ Stocké dans l'instance
              Utilisé à chaque fois qu'il faut parler à la BD
```

---

## 🎯 Résumé

**`connectionString` à la ligne 37 :**
1. ✅ Est défini avec la chaîne de connexion PostgreSQL
2. ✅ Est **capturé** par la lambda ligne 54
3. ✅ Est passé au constructeur de `NpgsqlGameRepository`
4. ✅ Est stocké dans l'instance et utilisé **à chaque appel à la BD**

**Après la méthode `ConfigureServices()` :**
1. Tous les services sont enregistrés dans `services`
2. Le code retourne à `Main()`
3. `serviceProvider` est construit (fin ligne 23)
4. L'application WinForms démarre

