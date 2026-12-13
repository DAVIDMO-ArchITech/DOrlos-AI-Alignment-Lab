import json
import math
import os
import shutil
import tempfile
import unittest
import torch
from scratch import demo, study, encode, read, Tiny, loss


class ScratchTests(unittest.TestCase):
    def test_body_is_identical(self):
        row=demo()[0]
        x,y=encode(row,True)
        u,v=encode(row,False)
        self.assertEqual(x[0],256)
        self.assertEqual(y[y!=-100].tolist(),v.tolist())
        self.assertEqual(bytes(v.tolist()).decode(),row["text"])
        self.assertEqual(len(x),len(y))
        self.assertEqual(len(u),len(v))

    def test_units(self):
        net=Tiny()
        for p in net.parameters():
            p.data.zero_()
        self.assertAlmostEqual(loss(net,[encode(r,True) for r in demo()[:3]]).item()/math.log(2),8,places=5)

    def test_factorial(self):
        parts=study([demo()[0],demo()[6],demo()[12]],[demo()[-1]],2,1)
        mixed,context,staged,both=parts["runs"]
        self.assertEqual(mixed["order"],context["order"])
        self.assertEqual(staged["order"],both["order"])
        self.assertEqual(sorted(mixed["order"]),staged["order"])
        for r in parts["runs"]:
            self.assertEqual(r["curve"][0],mixed["curve"][0])
            self.assertEqual(r["curve"][-1][0],6)

    def test_split_check(self):
        with self.assertRaises(ValueError):
            study(demo(),demo(),1,1)
        with self.assertRaises(ValueError):
            study(demo()[:3],demo()[5:],1,1)

    def test_stages(self):
        folder=tempfile.mkdtemp()
        path=os.path.join(folder,"rows.json")
        def check(rows):
            with open(path,"w",encoding="utf-8") as f:
                json.dump(rows,f)
            return read(path)
        world=dict(stage=6,context="Real world",preface="",text="Plain news.")
        self.assertEqual(len(check([world])),1)
        x,y=encode(world,True)
        u,v=encode(world,False)
        self.assertEqual(x.tolist(),u.tolist())
        for bad in [dict(world,stage=5),dict(world,stage=7),dict(world,text=" ")]:
            with self.assertRaises(ValueError):
                check([bad])
        shutil.rmtree(folder)


if __name__=="__main__":
    unittest.main()
