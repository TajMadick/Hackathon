## Beschreibung 

Diese C#-Library kann verwendet werden um Roboter von [Universal Robotics (UR)](https://www.universal-robots.com/de/) anzusteuern.
 
Alternativ zum echten, physischen Roboter kann auch ein [Simulator](#ur-sim) verwendet werden.
 
Diese Library ist ein Wrapper für die Befehle in der Skriptsprache: "URScript", die UR via TCP/IP Schnittstelle zur Verfügung stellt.

## Project Administration

| Title                  | Name(s)                                   |
| :--------------------- | :---------------------------------------- |
| Project manager        | Stefan Stockhammer                        |
| Deputy Project manager | -                                         |
| Developers             | Stefan Murauer, Stefan Stockhammer        |
| Customers              | -                                         |
| Key customers          | -                                         |

## Verwendung der Library

### Voraussetzungen Roboter

Damit der Roboter Befehle der Library entgegen nehmen kann, muss dieser im "Remote"-Modus sein. Siehe [Herstelleranleitung](https://www.universal-robots.com/manuals/EN/HTML/SW5_26/Content/prod-usr-man/software/PolyScope/content/hamburger_menu_g5/System_remote_en.htm?Highlight=Remote).

### Verbindungsaufbau

```csharp
using Fill.URLib;

var robotClient = new RobotClient("<IP>");
robotClient.Connect(RobotClientType.PrimaryClient);
```

`Connect` blockiert bis die Verbindung aufgebaut ist und der Roboter seinen Zustand gemeldet hat.

### Bewegung des Roboters
Der Roboter bietet diverse Bewegungs-Befehle (`MoveJ`, `MoveL`, ...).
Die genaue Funktion dieser Befehle ist in der Hersteller-Doku beschrieben.

```csharp
robotClient.MoveJ(new Pose(0, 0, 0, 0, 0, 0), 1.0, 1.0, true, new Pose(0, 0, , 0, 0, 0));

robotClient.MoveL(new Pose(0, 0, 0, 0, 0, 0), 1.0, 1.0, true, new Pose(0, 0, 0, 0, 0, 0));
```

Als Referenz für die Werte kann die "Base"-Ansicht aus dem "Move"-Tab des Bedienpanels verwendet werden:
![](./move_base.png)

Die Bewegungs-Befehle nehmen entweder eine `Pose` (Position + Rotation im Koordinatensystem) oder einen `JointVector` (Drehwinkel der Achsen) entgegen.

Einige der "Move"-Befehle bieten zudem mit dem Parameter `params Pose[] transformations` die Möglichkeit, Positionen zu transformieren. (Die Library verwendet dazu den URScript-Befehl `pose_trans`)
Dadurch kann beispielsweise mittels `MoveJ` die Pose `pose` relativ zu einer anderen Position in `transformations` übergeben werden.

Ein konkretes Beispiel für eine derartige Transformation ist die relative Bewegung innerhalb eines vordefinierten Bereichs ("Plane").

Diese "Planes" können als Transformation verwendet werden (Koordinaten der Ebenen können am Bedienpanel ausgelesen werden).

Um also innerhalb einer Plane auf die Position X: 50mm, Y: 50mm, Z: 0mm zu fahren, könnte folgender Befehl benutzt werden:
```csharp
var dropOffAreaOffset = new Pose(<X>, <Y>, <Z>, <rX>, <rY>, <rZ>); // Offsets siehe Bedienpanel
robotClient.MoveJ(new Pose(0.05, 0.05, 0, 0, 0, 0), 1.0, 1.0, true, dropOffAreaOffset);
```

Auch Rotationen können als zusätzliche, weitere Transformations-Parameter übergeben werden.

### Steuerung der Werkzeug-Ausgänge
```csharp
robotClient.SetToolDigitalOutput(0, false);
robotClient.SetToolDigitalOutput(1, false);
```

### Steuerung der digitalen Ausgänge
```
robotClient.SetDigitalOutput(0, true);
```

### Auslesen der digitalen Eingänge
Das Property `RobotClient.DigitalInputs` stellt diese als `bool[]` bereit.

### Multithreading-Verhalten
Skript-Befehle die via `RobotClient.SendCommand` gesendet werden, werden unmittelbar vom Roboter übernommen - das bedeutet: der momentan laufende Job wird unterbrochen!
Empfehlenswert ist daher die Verwendung der vordefinierten Befehlsmethoden (`MoveJ`, `SetDigitalOutput`, ...).
Diese bieten zusätzlich die `blocking` Option: Aufrufe blockieren bis der Befehl abgeschlossen oder das `RobotClient.BlockingCommandTimeout` abgelaufen ist.

Wird ein Befehl mit `blocking=true` aufgerufen, während bereits ein solcher läuft (Multithreading), führt der "unterbrechende" Aufruf zu einer Exception:
- der ursprüngliche Befehl wird fertig abgearbeitet
- der zweite "unterbrechende" Befehl wird nicht an den Roboter gesendet

## UR Sim
1. Container starten:
  - `docker run --rm -it -p 5900:5900 -p 6080:6080 -p 30001:30001 -p 30004:30004 universalrobots/ursim_e-series`
2. Im Browser verbinden:
  - http://localhost:6080/vnc.html
3. Payload einstellen, Safety Passwort vergeben, Roboter starten, ...
