#!/usr/bin/env python3
"""API locale simulée ; fournir la commande exécutant VenusOllamaIntriguesTests.
Exemple : python3 mod/tests-ollama-intrigues.py mono /tmp/VenusOllamaIntriguesTests.exe
Le port 11434 doit être libre. N'utiliser aucun Ollama réel pour ce test.
"""
import http.server
import json
import subprocess
import sys
import threading

if len(sys.argv) < 2:
    raise SystemExit('Fournir la commande du test compilé.')
records = []
class Handler(http.server.BaseHTTPRequestHandler):
    def log_message(self, *args): pass
    def answer(self, value):
        data = json.dumps(value).encode()
        self.send_response(200); self.send_header('Content-Type', 'application/json'); self.send_header('Content-Length', str(len(data))); self.end_headers(); self.wfile.write(data)
    def do_GET(self): self.answer({'models': [{'name': 'modele-test'}]})
    def do_POST(self):
        req = json.loads(self.rfile.read(int(self.headers['Content-Length'])))
        if req['model'] != 'modele-test' or req['stream'] is not False: raise ValueError('Requête inattendue')
        records.append(req)
        if req.get('format') == 'json':
            proposals = sum(1 for item in records if item.get('format') == 'json')
            response = json.dumps({'nom': 'Jean Test', 'trait': 'client manipulateur', 'detail': 'Il a dépassé ses limites.', 'nature': 5 if proposals == 1 else 99})
        else:
            response = 'POSITIF' if req['system'].startswith('Classe le ton') else 'Réponse simulée.'
        self.answer({'response': response})
server = http.server.HTTPServer(('127.0.0.1', 11434), Handler)
thread = threading.Thread(target=server.serve_forever, daemon=True); thread.start()
try: subprocess.run(sys.argv[1:], check=True)
finally: server.shutdown(); server.server_close(); thread.join()
if len(records) != 7: raise SystemExit('Nombre de requêtes inattendu.')
a, b = records[0]['prompt'], records[1]['prompt']
if ('souvenir privé alice' not in a or 'souvenir privé béa' in a or 'étouffer' not in a or
    'souvenir privé béa' not in b or 'souvenir privé alice' in b or 'étouffer' in b or 'Aucune décision' not in b):
    raise SystemExit('Isolation des connaissances ou souvenirs incorrecte.')
if 'Je te soutiens.' not in records[2]['prompt'] or 'Je te soutiens.' not in records[3]['prompt'] or not records[3]['system'].startswith('Classe le ton'):
    raise SystemExit('Saisie et classification non séparées.')
if 'fait supplémentaire vérifié' not in records[4]['prompt']: raise SystemExit('Contexte de scène absent.')
if any(record.get('format') != 'json' for record in records[5:]): raise SystemExit('Mode JSON de proposition absent.')
if any('Alice' in record['prompt'] or 'souvenir privé' in record['prompt'] for record in records[5:]): raise SystemExit('Une proposition divulgue des données de partie.')
print('API simulée : chaque locutrice reçoit uniquement ses connaissances et souvenirs.')
