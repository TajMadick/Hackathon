# Readme für HTL-Hackathon-Teilnehmer

## Roboter

Für den Hackathon 2026 wird der [UR3e](https://www.universal-robots.com/products/ur3e/) verwendet. In der [Hersteller-Anleitung für den UR3e](https://www.universal-robots.com/manuals/EN/PDF/SW5_26/user-manual-UR3e-PDF_online/710-943-00_UR3e_User_Manual_en_Global.pdf) sind die wichtigsten Infos enthalten.

### Kommunikation mit dem Roboter

Empfohlen wird die Verwendung der von Fill entwickelten ["Fill.URLib" (C# NuGet Paket)](./Fill.URLib.3.0.0.nupkg) um mit dem Roboter zu kommunizieren. Im [README der Library](./README%20-%20Fill.URLib.md) sind alle notwendigen Grund-Funktionen beschrieben.

Der Roboter hat die IP-Adresse: `192.168.100.1`.

## Kamera

Für den Hackathon 2026 wird eine [OAK-D S2 von Luxonis](https://shop.luxonis.com/products/oak-d-s2) eingesetzt.

### Kommunikation mit der Kamera

Um mit der Kamera zu arbeiten wird empfohlen, [Depth AI (Python oder C++) vom Kamera-Hersteller Luxonis](https://docs.luxonis.com/software-v3/) zu verwenden. Der Hersteller liefert auch [Beispiele](https://docs.luxonis.com/software-v3/depthai/examples/) um [auf den Kamera-Output zuzugreifen.](https://docs.luxonis.com/software-v3/depthai/examples/camera/camera_output/#Camera%20output-Source%20code)

## Sensoren und Aktoren

Neben Roboter und Kamera sind einige weitere Hardware-Komponenten vorgegeben:

- [Reedkontakt](https://de.wikipedia.org/wiki/Reedschalter) "Zylinder eingefahren"
- [Reedkontakt](https://de.wikipedia.org/wiki/Reedschalter) "Zylinder ausgefahren"
- Sensor (Schalter) für Teil / Spielstein-Erkennung
- Pneumatik-Zylinder
- Greifer

Um die Werte der Sensoren auszulesen bzw. den Zylinder und Greifer anzusteuern, müssen die digitalen Aus- und Eingänge des Roboters verwendet werden (siehe Hersteller-Anleitung, Kapitel 8.5 "Controller I/O" bzw. Kapitel 9.3 "Tool I/O" bzw. [README der Fill.URLib](./README%20-%20Fill.URLib.md)).

Hier die Belegung der Aus- und Eingänge des Roboters:

### Eingänge Roboter-Schaltschrank

| Index | Funktion             |
| ----- | -------------------- |
| 0     | nicht belegt         |
| 1     | nicht belegt         |
| 2     | nicht belegt         |
| 3     | nicht belegt         |
| 4     | Zylinder eingefahren |
| 5     | Zylinder ausgefahren |
| 6     | Teil erkannt         |
| 7     | Teil nicht erkannt   |

### Ausgänge Roboter-Schaltschrank

| Index | Funktion           |
| ----- | ------------------ |
| 0     | Zylinder ausfahren |
| 1     | Zylinder einfahren |
| 2     | Greifer auf        |
| 3     | Greifer zu         |
| 4     | nicht belegt       |
| 5     | nicht belegt       |
| 6     | nicht belegt       |
| 7     | nicht belegt       |

### Werkzeug-Ausgänge

| Index | Funktion     |
| ----- | ------------ |
| 0     | nicht belegt |
| 1     | nicht belegt |
