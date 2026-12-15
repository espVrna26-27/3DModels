"""Genera tres atlas de datos nuevos en una carpeta independiente. Python 3, numpy, Pillow, g++ con OpenMP."""
from pathlib import Path
import tempfile
import subprocess
import os
import numpy as np
from PIL import Image

def main():
    source=Path(__file__).resolve().with_name('volumes.cpp')
    out=Path.cwd()/'Atlas_generados'
    out.mkdir(exist_ok=False)
    env=dict(os.environ)
    env.setdefault('OMP_NUM_THREADS', str(min(4,os.cpu_count() or 1)))
    with tempfile.TemporaryDirectory() as tmp:
        tmp=Path(tmp)
        (tmp/'frames').mkdir()
        binary=tmp/'volumes'
        subprocess.run(['g++','-std=c++17','-march=native','-ffast-math','-O3','-fopenmp',str(source),'-o',str(binary)],check=True)
        for k,name in enumerate(('Flama','Fum','Esclat')):
            print('Generando',name,flush=True)
            subprocess.run([str(binary),str(k)],env=env,cwd=tmp,check=True)
            atlas=np.empty((2048,2048,4),dtype=np.uint8)
            for i in range(64):
                data=np.fromfile(tmp/'frames'/f'{k}_{i:02}.raw',dtype='uint8').reshape((256,256,4))
                if k==1:
                    mass=data[:,:,3].sum()
                    delta=round(127-(data[:,:,3]*np.arange(256)[:,None]).sum()/max(1,int(mass)))
                    data=np.roll(data,delta,axis=0)
                    if delta>0: data[:delta]=0
                    if delta<0: data[delta:]=0
                data[:2]=0
                data[-2:]=0
                data[:,:2]=0
                data[:,-2:]=0
                data[data[:,:,3]==0]=0
                row,col=divmod(i,8)
                atlas[256*row:256*row+256,256*col:256*col+256]=data
            Image.fromarray(atlas).save(out/(name+'.png'),compress_level=7)
    print(out)

if __name__=='__main__':
    main()
