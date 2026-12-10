import { HttpErrorResponse } from '@angular/common/http';

const descriptions: Record<string, string> = {
  'A robot move is already in progress.': 'Der Roboter führt gerade einen Zug aus. Bitte warte, bis er fertig ist.',
  'The selected cell is occupied.': 'Das gewählte Feld ist belegt. Wähle ein freies Feld.',
  'The game has already ended.': 'Das Spiel ist beendet. Für eine neue Runde kannst du das Spielfeld zurücksetzen.',
  'Es gibt keine Züge mehr': 'Alle Felder sind belegt.',
  'Waiting for camera.': 'Das erste Kamerabild steht noch aus.',
  'Camera returned an invalid 3x3 grid.': 'Das Kamerabild liefert kein gültiges 3×3-Spielfeld.',
  'Camera did not provide a frame within 3 seconds.': 'Die Kamera hat seit drei Sekunden kein Bild geliefert. Prüfe die Kameraverbindung.',
  'Conflicting bolt sensors: DI4 (retracted) and DI5 (extended) are both active.':
    'Die Zylindersensoren DI4 und DI5 melden gleichzeitig „eingefahren“ und „ausgefahren“. Prüfe die Sensoren.',
  'Bolt position unknown: neither DI4 (retracted) nor DI5 (extended) is active.':
    'Die Position des Zylinders ist unklar. Weder DI4 noch DI5 meldet eine Endlage.',
  'Component sensor signals DI6 and DI7 are inconsistent.': 'Die Signale des Bauteilsensors (DI6/DI7) widersprechen sich. Prüfe den Sensoranschluss.',
  'Component Sensor abgesteckt': 'Die Signale des Bauteilsensors (DI6/DI7) widersprechen sich. Prüfe den Sensoranschluss.',
  'The taught placement route ends outside the field approach.': 'Die gespeicherte Roboterbahn endet außerhalb des Zielfelds. Das Team muss die Bahn prüfen.',
  'Robot joints differ from the taught placement route.': 'Die Gelenkstellung passt nicht zur gespeicherten Roboterbahn. Das Team muss die Startposition prüfen.',
  'Stopped Robot! Hardware is not fully operational!': 'Der Roboter hat den Zug wegen einer Gerätestörung unterbrochen.',
};

const seconds = new Intl.NumberFormat('de-AT', { maximumFractionDigits: 3 });

export function describeFault(detail: string): string {
  detail = detail.trim();
  const timeout = /^(Extension|Retraction) timed out waiting for (DI[45]) \((?:extended|retracted)\) after (\d+) ms\.$/.exec(detail);
  if (timeout) {
    const position = timeout[1] === 'Extension' ? 'ausgefahren' : 'eingefahren';
    return `Der Zylinder hat „${position}“ nach ${seconds.format(Number(timeout[3]) / 1000)} s nicht bestätigt. Prüfe den Sensor ${timeout[2]}.`;
  }
  const route = /^Placement route for row (\d+), column (\d+) has not been taught\.$/.exec(detail);
  if (route) return `Für Zeile ${Number(route[1]) + 1}, Spalte ${Number(route[2]) + 1} fehlt die gespeicherte Roboterbahn.`;
  if (detail.startsWith('Choose a cell on the board.')) return 'Wähle ein Feld innerhalb des 3×3-Spielfelds.';
  if (detail.startsWith('Camera unavailable:')) {
    const reason = detail.slice('Camera unavailable:'.length).trim().split('\n')[0].trim();
    return descriptions[reason] ?? 'Die Kamera liefert kein auswertbares Bild. Prüfe die Kameraverbindung.';
  }
  return descriptions[detail] ?? detail;
}

export function requestError(error: unknown, operation: 'Spielzug' | 'Zurücksetzen' | 'Spielfeld' | 'Roboterstatus') {
  let detail = '';
  let status: number | undefined;
  if (error instanceof HttpErrorResponse) {
    if (error.status > 0) {
      status = error.status;
      const body = error.error;
      const reason = typeof body === 'string' ? body : body?.detail ?? body?.fehler ?? body?.Fehler ?? body?.title;
      if (typeof reason === 'string' && !reason.trimStart().startsWith('<')) detail = describeFault(reason);
      if (!detail) detail = 'Der Server konnte die Anfrage nicht verarbeiten.';
    } else {
      detail = 'Der Spielserver antwortet nicht. Prüfe die Verbindung.';
      if (operation === 'Spielzug') detail += ' Prüfe vor einem weiteren Start, ob der Roboter den Zug bereits ausführt.';
    }
  } else if (error instanceof Error) {
    detail = describeFault(error.message);
  }
  detail ||= 'Die Ursache der Störung ist unbekannt.';
  return { detail, message: `${operation}${status ? ` (HTTP ${status})` : ''}: ${detail}` };
}
