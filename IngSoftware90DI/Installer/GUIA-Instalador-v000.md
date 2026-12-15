# Guía: generar el instalador v000

Todo se hace en **Windows**, en `C:\Repos\IngSoftwareProyecto\IngSoftware90DI`.

Al final vas a tener `Installer\Output\IngSoftware_90DI_v000.exe`.

---

## 0. Qué tenés que tener instalado (una sola vez)

| Herramienta | Para qué | Dónde |
|---|---|---|
| .NET SDK 8 | `dotnet publish` | https://dotnet.microsoft.com/download/dotnet/8.0 |
| Inno Setup 6 | compilar el `.iss` | https://jrsoftware.org/isdl.php |
| SQL Server Express + SSMS | exportar la base y probar | (ya los tenés) |
| SqlPackage (zip, **Windows .NET**) | lo empaqueta el instalador | https://learn.microsoft.com/sql/tools/sqlpackage/sqlpackage-download → "Windows (.NET)" zip |

---

## 1. Traer el código final

```bash
git switch dev
```

```bash
git pull
```

Tiene que quedar en `6620079` o posterior (incluye PR #29, #30 y #31).

Tus dos cambios sin commitear (`BackupBLL_90DI.cs`, `UI_90DI.csproj`) son cosméticos: no afectan el instalador.

---

## 2. Marcar la versión v000

En `Installer\IngSoftware_90DI.iss`, cambiar las líneas:

```
#define AppVersion   "1.0"
...
OutputBaseFilename=IngSoftware_90DI
```

por:

```
#define AppVersion   "0.0.0"
...
OutputBaseFilename=IngSoftware_90DI_v000
```

---

## 3. Preparar la base que va adentro del instalador

El bacpac que hoy está en `Installer\` es de **julio** (modelo viejo de DV). **No sirve.**

1. En SSMS, abrir tu base `IngSoftware90DI` (la de desarrollo, con el modelo ValorDV + maestra).
2. **Limpiar los datos de prueba** antes de exportar:
   - Borrar usuarios de test (`admin2`, `usertest`, etc.) y cualquier mail real.
   - Dejar el `admin` con una contraseña conocida para la entrega.
   - Opcional: vaciar la bitácora (`Eventos_90DI`).
   - Podés usar `Script Bd\Instalador\99_LimpiarBD_ParaInstalador_90DI.sql` (revisalo antes: es de julio).
3. Reparar los DV para que la base quede íntegra después de la limpieza:
   ```sql
   EXEC sp_RecalcularTodo_90DI;
   EXEC sp_VerificarTodo_90DI;   -- todo tiene que dar INTEGRO
   ```
4. Exportar: clic derecho sobre la base → *Tasks → Export Data-tier Application…* → guardar como
   `Installer\IngSoftware90DI.bacpac` (pisando el viejo).

> Alternativa rápida: copiar `DB\IngSoftware90DI.bacpac` (el del 15/12, ya tiene el modelo nuevo) a `Installer\`.
> Pero **tiene admin2, usertest y un mail real**. Para la entrega conviene el export limpio.

---

## 4. Poner SqlPackage completo

En `Installer\SqlPackage\` hoy solo hay 9 archivos de texto (xml/json). **Falta `sqlpackage.exe` y sus DLL** (están ignorados por git).

1. Descargar el zip de SqlPackage para Windows (.NET).
2. Descomprimirlo **adentro** de `Installer\SqlPackage\` (que quede `Installer\SqlPackage\sqlpackage.exe`).

Sin esto el instalador se instala, pero **no crea la base** (el log en `%TEMP%\IngSoftware_90DI_provision.log` dice "No se encontró SqlPackage").

---

## 5. Publicar la app en Release

Importante: **Release**, así no entra el atajo de login `.` / `.` que solo existe en Debug.

Borrar primero la publicación vieja (es de septiembre):

```bash
rmdir /s /q Installer\publish
```

```bash
dotnet publish "IngSoftware90DI/UI_90DI.csproj" -c Release -r win-x64 --self-contained true -o Installer/publish
```

Chequear que en `Installer\publish\` estén `UI_90DI.exe`, `BLL_90DI.dll`, `DAL_90DI.dll` con fecha de hoy.

No hace falta `dal.settings.json` en publish: lo escribe el instalador con la instancia elegida.

---

## 6. Compilar el instalador

1. Abrir `Installer\IngSoftware_90DI.iss` con Inno Setup.
2. *Build → Compile* (o F9).
3. Sale `Installer\Output\IngSoftware_90DI_v000.exe`.

Si falla, casi siempre es un archivo faltante: `publish\*`, `IngSoftware90DI.bacpac` o `SqlPackage\*`.

---

## 7. Probarlo antes de entregar

Ideal en una PC/VM limpia con SQL Express. Si lo probás en tu máquina, **primero renombrá o borrá tu base** `IngSoftware90DI`, porque si ya existe el instalador **no la importa** (usa la que hay).

Checklist:

- [ ] El asistente muestra la instancia SQL (ej. `.\SQLEXPRESS`).
- [ ] Termina sin el mensaje "No se pudo preparar la base de datos".
- [ ] En SSMS aparece la base `IngSoftware90DI` con `DigitoVerificadorMaestro_90DI`.
- [ ] La app abre maximizada y centrada.
- [ ] Login con `admin` → entra sin aviso de integridad.
- [ ] Login con `.` / `.` → **no** entra (confirma que es Release).
- [ ] Crear un usuario, cambiar contraseña, ver bitácora → sin errores.
- [ ] Backup → genera el `.bak`; Restore → vuelve y la integridad da OK.
- [ ] Cambiar idioma a inglés → nada se pisa.
- [ ] Probar a 125% y 150% de escala de Windows.
- [ ] Desinstalar desde "Agregar o quitar programas" funciona.

Si la base no se crea: mirar `%TEMP%\IngSoftware_90DI_provision.log`.

---

## 8. Entregar

- El archivo a entregar es solo `Installer\Output\IngSoftware_90DI_v000.exe`.
- `publish\`, `Output\` y `*.bacpac` de `Installer\` están en `.gitignore` (no se suben).
- Si querés dejar registro: commitear solo el cambio de versión del `.iss` y crear un tag:

```bash
git tag v000
```

---

## Notas / riesgos conocidos

- **Permisos de SQL:** el instalador usa autenticación de Windows. El usuario que instala tiene que poder crear bases en esa instancia (en SQL Express local, el usuario que lo instaló normalmente puede).
- **Backups:** se guardan en la carpeta de backup por defecto de la instancia SQL (no en la carpeta de la app), así que no hay problema de permisos.
- **Hallazgos abiertos del E2E** (no bloquean el instalador): un admin puede desactivarse a sí mismo; textos largos en bitácora (`varchar(100)`); el login generado conserva acentos.
