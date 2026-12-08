#!/usr/bin/env python3
"""Maquettes d'interactions, sans bureau ou portrait inventés."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
P=Path(__file__).resolve().parent
F='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'; FB='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
def f(n,b=False): return ImageFont.truetype(FB if b else F,n)
def text(d,x,y,t,size=20,bold=False,fill='#f8eef6'): d.text((x,y),t,font=f(size,bold),fill=fill)
def wrap(d,s,width,size=21):
 words=s.split(); lines=[]; line=''
 for word in words:
  candidate=(line+' '+word).strip()
  if line and d.textlength(candidate,font=f(size))>width: lines.append(line); line=word
  else: line=candidate
 if line: lines.append(line)
 return lines
def button(d,box,label):
 d.rounded_rectangle(box,3,fill='#504950',outline='#bc90a8',width=1)
 a,b,c,e=box; boxtext=d.textbbox((0,0),label,font=f(17,True)); text(d,(a+c-(boxtext[2]-boxtext[0]))/2,b+(e-b-21)/2,label,17,True)
examples=[
 ('01-annonce','L’annonce',"Je suis enceinte. Je ne m'attendais pas à devoir te l'annoncer comme ça… J'ai besoin qu'on en parle, vraiment.","D'accord. Qu'est-ce qui t'inquiète le plus ?"),
 ('02-anxiete','Besoin de réconfort',"J'essaie de garder la tête froide, mais j'ai la trouille. Si tout change d'un coup, est-ce que tu seras encore là ?","Oui. On va prendre les choses une par une."),
 ('03-directe','Réaction franche',"Je ne vais pas tourner autour du pot : c'est mon corps qui encaisse, alors écoute-moi avant de décider quoi que ce soit.","Je t'écoute. Dis-moi ce que tu veux."),
 ('04-fatigue','Fatigue et travail',"Je suis crevée et je n'ai pas envie de faire semblant d'aller bien devant les clients. On peut parler de mon travail ?","Qu'est-ce qui te pèse le plus aujourd'hui ?"),
 ('05-carpe-diem','Une fille optimiste',"Bon, c'est un sacré imprévu… mais on n'est pas obligés de paniquer tout de suite. On va trouver une solution, non ?","Oui. Réfléchissons à la suite ensemble."),
 ('06-continuation','Poursuivre la grossesse',"Si je continue cette grossesse, j'ai besoin de savoir ce qui nous attend. Je ne veux pas d'un beau discours qui s'évapore demain.","Parlons de ce qu'on peut préparer."),
 ('07-interruption','Envisager une interruption',"Il faut aussi qu'on parle d'une interruption. Je ne sais pas encore ce que je veux, et j'ai besoin qu'on me laisse réfléchir.","Je ne te demande pas de décider maintenant."),
 ('08-creche','Après la naissance',"La crèche me rassure un peu, mais j'ai encore plein de questions. Et toi, comment tu vois la suite pour le bébé ?","Explique-moi ce qui te rassure dans cette idée."),
 ('09-confiance','Confiance et désaccord',"La dernière fois, j'ai eu l'impression que tu avais déjà décidé sans moi. Ça m'a vraiment blessée, tu sais.","Tu as raison, j'aurais dû mieux t'écouter."),
 ('10-terme','À l’approche du terme',"Le terme approche, et là je commence à flipper pour de bon. Promets-moi qu'on ne va pas attendre le dernier moment pour s'organiser.","On va préparer la suite dès maintenant.")]
for file,title,rep,input_text in examples:
 im=Image.new('RGB',(1568,882),'#242128');d=ImageDraw.Draw(im)
 d.rectangle((0,0,1568,42),fill='#171219'); text(d,20,9,'MAQUETTE — dialogue fictif • ni capture du jeu ni réponse réelle d’Ollama',19,True,fill='#ffe0ee')
 text(d,70,68,title,23,True,fill='#f0bed3')
 d.rounded_rectangle((176,110,525,525),5,outline='#8a7c88',width=2,fill='#302c33')
 text(d,220,245,'PORTRAIT EN PIED',22,True,fill='#c9bdc7'); text(d,238,280,'DE LA FILLE',22,True,fill='#c9bdc7'); text(d,219,321,'emplacement indicatif',16,fill='#a99ba8')
 text(d,670,280,'BUREAU DU JEU',24,True,fill='#a89ca6'); text(d,616,319,'non disponible pour cette maquette',18,fill='#a89ca6')
 d.rounded_rectangle((75,545,1493,845),5,fill='#241628',outline='#b28ba3',width=2)
 text(d,105,565,'Personnage exemple',22,True)
 for i,line in enumerate(wrap(d,rep,1300,21)): text(d,105,606+i*28,line,21)
 d.rectangle((105,715,1105,753),fill='#eee7eb',outline='#d7c4d0',width=1);text(d,115,723,input_text,18,fill='#241b23')
 button(d,(1120,715,1330,753),'Envoyer'); button(d,(105,765,405,808),'Soutenir (bien-être du mod)');button(d,(420,765,760,808),"Parlons d’une interruption.");button(d,(775,765,1075,808),'On en reparlera.');button(d,(1135,790,1355,830),'Autre sujet')
 im.save(P/(file+'.jpg'),quality=90,optimize=True)
