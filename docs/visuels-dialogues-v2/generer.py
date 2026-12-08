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
 ('01-annonce','Annonce au patron',"Patron… je suis enceinte. J'ai fait une erreur avec un client et maintenant je ne sais pas comment te l'annoncer autrement.","D'accord. Dis-moi ce qui te préoccupe."),
 ('02-anxiete','Inquiète et réservée',"J'ai merdé avec un client, je le sais. Mais j'ai vraiment la trouille, patron… Est-ce que je vais perdre ma place ici ?","On va d'abord parler de ta situation."),
 ('03-colere','Colère contre le patron',"Putain, je sais que j'ai fait une connerie ! Pas la peine de me le balancer à la gueule encore une fois. Tu veux m'écouter ou pas ?","Je t'écoute. Explique-moi ce que tu veux."),
 ('04-fatigue','Fatigue pendant le travail',"Patron, je suis crevée et les clients me pompent le peu d'énergie qu'il me reste. J'ai besoin qu'on parle de mes horaires.","Qu'est-ce qui te soulagerait au travail ?"),
 ('05-carpe-diem','Une réaction carpe diem',"Un client, une erreur… et me voilà enceinte. Sacré bordel ! Mais je suis encore debout, patron : on va trouver comment gérer ça.","Tu as déjà une idée de ce que tu veux ?"),
 ('06-influence','Une préférence suggérée',"Je sais que tu dois penser au club, patron. Justement, une place à la crèche me permettrait de rester disponible. Tu y as pensé ?","Explique-moi pourquoi c'est important pour toi."),
 ('07-interruption','Une décision difficile',"J'ai envisagé une interruption, patron. J'ai fait une erreur avec ce client, mais je ne veux pas qu'on décide pour moi à la va-vite.","Je t'écoute. Prends le temps de m'expliquer."),
 ('08-client','Le père est un client',"Le père est un client, pas toi, patron. Pour l'instant je veux surtout savoir comment tu comptes gérer ma place au club.","Parlons de ce que tu souhaites pour la suite."),
 ('09-desaccord','Elle conteste son patron',"Tu regardes ça comme un problème pour le club. Moi, c'est ma vie qui change, bordel. Mon avis compte aussi, non ?","Oui. Dis-moi ce que je n'ai pas compris."),
 ('10-terme','Préparer la suite',"Le terme approche et j'en mène pas large. Patron, il faudra décider pour la crèche ou le placement… mais écoute ce que j'en pense d'abord.","Je t'écoute. Quelle solution préfères-tu ?")]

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
