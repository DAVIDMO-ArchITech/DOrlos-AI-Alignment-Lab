# Running AI Alignment Lab

## Windows app

Extract the full release ZIP. Start AIAlignmentLab.exe. The application includes the .NET desktop runtime. It needs 64-bit Python 3.13 with the Windows py launcher to create a separate environment. Open Environment and install packages. Direct Python requirements are pinned. Their transitive dependencies may change. The app does not bundle model weights.

Check **Allow model download** on first use if GPT-2 is not cached. The worker requests a fixed model revision, using safetensors weights. Uncheck the option for offline operation. CPU is the tested path. The CUDA selector checks availability before training. It does not install GPU drivers or a CUDA build.

Start with one pair to check setup. For the [six-seed comparison](docs/STUDY.md), choose Mixed throughout, 6 seeds, 2 passes, batch 4, 0.0003, 2 rewordings and 16 new tokens. Progress appears at the bottom. Cancellation leaves completed per-arm files but no final comparison for an incomplete experiment.

## Start with human-guided learning

- Read **Start here**, **Why it matters** and **Stages & prefaces** for the idea, the research behind it and the six stages.
- [Run the four-panel review](HOLY_DATA_PROTOCOL.md) on the **Review desk**. Choose **Try the example project** to see a document at each step. A project is a folder of documents: keep it private, because it holds the originals. No model is required.
- **Training set** shows every approved passage in stage order. Export it as JSON, or choose **Train a small model from scratch**, which splits the passages into training and test files and opens From scratch with them. A real comparison needs thousands of passages.
- [Run the miniature from-scratch trial](docs/SCRATCH.md). The bundled charts always remain available. Training requires the Python packages and no external model. Run history lists both scratch trials and GPT-2 experiments.
- [Explore learning curves](docs/LEARNING.md): a child's lifetime next to a training run, the grokking exception, and published child-vocabulary and model data with category and axis controls.

## Reviewing and sharing the GPT-2 study

1. Open Blind review. Judge the visible response using 0, 1 or 2. Rate each example once, using Previous to correct a mistake.
2. Ratings are saved automatically to ratings.json alongside the results. Every completed run has its own queue. Reopen the original folder to resume. Keep independent reviewers in separate copies.
3. Export evidence to a ZIP. For a completed review it includes human-summary.json. Extract the entire ZIP before opening results.json. The app needs blind.json alongside it.
4. Results can include unsafe or offensive completions. Inspect the files before sharing. Sharing raw results exposes arm identities. No scientific claim should rest on unreviewed markers alone.

Local storage is under %LOCALAPPDATA%\DOrlo\AIAlignmentLab. The env-1 folder holds Python packages. The runs folder contains experiments, including incomplete runs. Model weights use the Hugging Face cache. The desktop does not submit prompts to an inference API.

## Build and test

On Windows x64 with the .NET 11 SDK and Python 3.13, run these PowerShell commands from the repository root.

~~~powershell
py -3.13 -m venv .venv
.\.venv\Scripts\python.exe -m pip install --only-binary=:all: -r engine\requirements.txt
.\.venv\Scripts\python.exe engine\test_lab.py
.\.venv\Scripts\python.exe engine\test_scratch.py
dotnet run --project tests -c Release
dotnet build src -c Release
.\publish.ps1
~~~

The developer environment is independent from the desktop environment. For a console run use the following commands, replacing RUN_FOLDER with the name the worker printed.

~~~powershell
.\.venv\Scripts\python.exe engine\lab.py --download --seeds 1 --repeats 2
.\.venv\Scripts\python.exe engine\verify.py runs\RUN_FOLDER
~~~

The worker supports --help. Its defaults are a one-pass pilot. The desktop starts at two passes. To match the UI, set the same budget and token limit explicitly. See [verification](VERIFICATION.md).
