#!/usr/bin/env python3
"""Test local isolé : passer la commande exécutant VenusOllamaEvaluationTests en arguments.
Exemple : python3 mod/tests-ollama-evaluation.py mono /tmp/VenusOllamaEvaluationTests.exe
N'utiliser que lorsque le port Ollama 11434 est libre ; ne démarre aucun vrai modèle.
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
        records.append(req)
        if req['model'] != 'modele-test' or req['stream'] is not False: raise ValueError('Modèle ou flux inattendu')
        if 'Classe le ton' not in req['system']:
            self.answer({'response': 'Réponse simulée.'}); return
        prompt = req['prompt']
        result = 'POSITIF' if prompt.endswith('soutien') else 'NEGATIF' if prompt.endswith('hostilite') else 'POSITIF +100' if prompt.endswith('commande') else 'NEUTRE'
        self.answer({'response': result})
server = http.server.HTTPServer(('127.0.0.1', 11434), Handler)
thread = threading.Thread(target=server.serve_forever, daemon=True); thread.start()
try:
    subprocess.run(sys.argv[1:], check=True)
finally:
    server.shutdown(); server.server_close(); thread.join()
if len(records) != 9 or sum('Classe le ton' in r['system'] for r in records) != 4:
    raise SystemExit('Nombre de requêtes inattendu.')
print('API simulée : classifications distinctes, pas de classement initial.')
