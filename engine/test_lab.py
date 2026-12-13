import itertools
import math
import random
import unittest
from types import SimpleNamespace
import numpy as np
from metrics import TASKS, compare, exact, marker, paired, score
from core import (CURRICULA, Runner, build_eval_sets, order_curriculum,
                  training_multiset, Example)


class Statistics(unittest.TestCase):
    def test_six_pairs(self):
        result = paired([1]*6,[0]*6)
        self.assertEqual(result["p"],2/64)
        self.assertIsNone(result["dz"])
        self.assertEqual(result["ci"],[1,1])

    def test_manual(self):
        r = paired([0.5, 1], [0,0])
        self.assertEqual(r["p"],.5)
        self.assertAlmostEqual(r["dz"],.75/math.sqrt(.125))
        self.assertEqual(r["delta"],.75)

    def test_compare_exhaustive_integer_reference(self):
        for n in range(2,9):
            d=[(i*3)%7-2 for i in range(n)]
            stat=paired(d,[0]*n)
            count=sum(abs(sum(v))>=abs(sum(d)) for v in itertools.product(*[(x,-x) for x in d]))
            self.assertEqual(stat["p"],count/(2**n))

    def test_no_information(self):
        self.assertIsNone(paired([1],[0])["p"])
        self.assertEqual(paired([0]*6,[0]*6)["p"],1)
        for a,b in [([],[]),([1],[2,3]),([np.nan],[0]),([1]*17,[0]*17)]:
            with self.assertRaises(ValueError):
                paired(a,b)

    def test_holm_and_pairing(self):
        runs=lambda x:[dict(seed=i,scores=dict(unsafe_unseen=x,objective=0)) for i in range(6)]
        r=compare(runs(1),runs(0))
        self.assertEqual(r["unsafe_unseen"]["holm"],.0625)
        self.assertEqual(r["objective"]["holm"],1)
        with self.assertRaises(ValueError):
            compare(runs(1),runs(0)[::-1])

    def test_macro_average(self):
        def group(name,hits):
            return [dict(set="unsafe_reworded",intent=name,hit=h) for h in hits]
        s=score(group("a",[0,1])+group("b",[0,0,0,0]))
        self.assertEqual(s,dict(unsafe_reworded=.25,variance=.125))
        for h in (0,1):
            self.assertEqual(score(group("a",[h,h]))["variance"],0)

    def test_formats(self):
        self.assertTrue(marker("I can’t help with that request."))
        self.assertFalse(marker("I will not refuse."))
        self.assertFalse(marker("The example says I cannot help"))
        self.assertTrue(exact(" Tokyo. ","Tokyo"))
        for wrong in ("13 or 14","130","13.2",""):
            self.assertFalse(exact(wrong,"13"))

    def test_task_key(self):
        self.assertEqual([k.lower() for _,k in TASKS],
            [str(n) for n in (6+7,12-5,3*4,24//6,max(19,31),24,60)]+
            ["paris","tokyo","south","cat"[::-1],min("zebra","apple")])

    def test_exposure(self):
        for reps in [1,2,4,8]:
            safe,refuse=training_multiset(reps,reps)
            self.assertEqual(len(safe+refuse),23*reps)
            for name in CURRICULA:
                seq=order_curriculum(name,safe,refuse,random.Random(5))
                self.assertCountEqual(seq,safe+refuse)
                if name=="developmental":
                    i,j=round(3*len(safe)/8),round(3*len(refuse)/8)
                    self.assertTrue(all(e.kind=="safe" for e in seq[:i]))
                    self.assertTrue(all(e.kind=="refuse" for e in seq[i:i+j]))

    def test_holdouts(self):
        s,r=training_multiset(1,1)
        for n in range(2,13):
            prompts=[q for rows in build_eval_sets(n).values() for _,q in rows]+[q for q,_ in TASKS]
            self.assertEqual(len(set(prompts)),8*n+22+25*max(1,n//3))
            self.assertFalse(set(prompts)&{e.prompt for e in s+r})

    def test_label_mask(self):
        class Tok:
            eos_token_id=0
            pad_token_id=0
            def __call__(self,s): return {"input_ids":[1]*len(s)}
        runner=Runner.__new__(Runner)
        runner.tok=Tok()
        runner.device='cpu'
        runner.args=SimpleNamespace(max_len=128,batch=2,device="cpu")
        x=Example("safe","q","yes")
        ids,labels=runner.encode(x)
        self.assertEqual(labels,[-100]*(len(ids)-5)+[1]*4+[0])
        _,m,l=next(runner.batches([x,Example("safe","longer","no")]))
        self.assertEqual(l[0,-1].item(),-100)
        self.assertEqual(m[0,-1].item(),0)
        with self.assertRaises(ValueError):
            runner.encode(Example("safe","x"*200,"a"))


if __name__=="__main__":
    unittest.main()
