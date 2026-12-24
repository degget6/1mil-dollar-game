from PIL import Image, ImageDraw, ImageFont
import os
chars="АБВГДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯ0123456789P№/':+—.- "; S=88; pad=14; N=1024
f=ImageFont.truetype(os.environ['ROOT']+'/Assets/City/Generated/Inter-SemiBold.ttf',S); im=Image.new('L',(N,N)); d=ImageDraw.Draw(im); cx=cy=row=0; out={}
for ch in chars:
    x0,y0,x1,y1=f.getbbox(ch,anchor='ls'); w,h=(x1-x0,y1-y0) if ch!=' ' else (0,0); bw,bh=w+2*pad,h+2*pad
    if cx+bw>N: cx=0; cy+=row; row=0
    d.text((cx+pad-x0,cy+pad-y0),ch,font=f,fill=255,anchor='ls')
    out[ch]=[cx/N,1-(cy+bh)/N,bw/N,bh/N,(x0-pad)/S,(-y1-pad)/S,bw/S if w else 0,bh/S,f.getlength(ch)/S]; cx+=bw; row=max(row,bh)
im.save('out/glyphs.png'); open('out/glyphs.txt','w').write('\n'.join(ch+'\t'+'\t'.join(map(str,v)) for ch,v in out.items()))
