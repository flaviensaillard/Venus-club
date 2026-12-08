#!/usr/bin/env python3
"""Propositions illustratives : jamais des captures du jeu."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageOps
P=Path(__file__).resolve().parent; R=P.parent.parent
F='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'; B='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
def font(n,b=False): return ImageFont.truetype(B if b else F,n)
def text(d,xy,s,n=22,b=False,fill='#fff1f7'): d.text(xy,s,font=font(n,b),fill=fill)
def button(d,box,s,active=False):
 d.rounded_rectangle(box,4,fill='#c82175' if active else '#574c57',outline='#ef8dbd',width=2)
 a,b,c,e=box; w=d.textbbox((0,0),s,font=font(21,True))[2]; text(d,((a+c-w)//2,b+(e-b-25)//2),s,21,True)
def save(im,name):
 d=ImageDraw.Draw(im); d.rectangle((0,0,1568,36),fill='#211722'); text(d,(20,5),'MAQUETTE — personnage fictif, pas une capture du jeu',19,True,fill='#ffd4e9'); im.save(P/name,quality=90,optimize=True)
def scene(msg,name):
 im=ImageOps.fit(Image.open(R/'assets-mod/bureau-discussion.jpg').convert('RGB'),(1568,882)); portrait=ImageOps.fit(Image.open(P/'portrait-exemple.jpg').convert('RGB'),(360,480)); im.paste(portrait,(190,70))
 d=ImageDraw.Draw(im); d.rounded_rectangle((75,545,1493,845),8,fill='#241528',outline='#c97ba4',width=3); text(d,(105,565),'Personnage exemple',27,True); text(d,(105,610),msg,23)
 for box,s in [((105,710,485,765),'On va gérer ça ensemble.'),((505,710,915,765),"Parlons d’une interruption."),((935,710,1335,765),'On en reparlera.')]: button(d,box,s)
 save(im,name)
def screen(tab,content,name):
 im=Image.new('RGB',(1568,882),'#201b23'); bg=ImageOps.fit(Image.open(R/'assets-mod'/('creche.jpg' if tab=='Crèche' else 'cabinet-medical.jpg')).convert('RGB'),(870,700)); im.paste(bg,(350,100)); veil=Image.new('RGBA',(820,630),(25,10,29,210)); im.paste(veil,(375,130),veil); d=ImageDraw.Draw(im)
 text(d,(400,140),'Suivi du club',26,True); button(d,(1110,140,1170,180),'X',True)
 for x,t in [(400,'Grossesses'),(660,'Lactation'),(920,'Crèche')]: button(d,(x,190,x+230,245),t,t==tab)
 text(d,(400,270),content[0],21); text(d,(400,355),content[1],25,True); text(d,(400,398),content[2],22)
 for i,label in enumerate(content[3:]): button(d,(400+i*245,500,625+i*245,548),label)
 save(im,name)
scene("Je suis crevée, et cette grossesse me fout les jetons.\nJe veux qu'on parle de ce bébé, sans tourner autour du pot.",'01-discussion-bureau.jpg')
scene("D'accord. Alors ne me laisse pas tomber quand ça deviendra compliqué.",'02-reaction-soutien.jpg')
screen('Grossesses',['Suivi activé','Personnage exemple','Enceinte • Pilule : non','Pilule','Discuter','Messages'],'03-grossesses.jpg')
screen('Lactation',['Collecte individuelle et préparation','Personnage exemple','Lactation • Lait collecté','Collecter','Préparer'],'04-lactation.jpg')
screen('Crèche',['Enfants accueillis et décisions','Personnage exemple','Enfants à la crèche','Voir','Placement'],'05-creche.jpg')
