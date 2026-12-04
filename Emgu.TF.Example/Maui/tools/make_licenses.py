#!/usr/bin/env python3
# Copyright (C) 2004-2026 by EMGU Corporation. All rights reserved.
"""Builds Resources/Raw/licenses.json.gz, the MAUI demo's open-source licence list (LicensesPage).

Every entry is something the app ships or downloads: the .NET packages the demo restores for Android and Mac
Catalyst (from `dotnet list package --include-transitive`, licences read from the NuGet cache), TensorFlow itself and
a curated list of the major native third-party libraries it bundles, Emgu CV and OpenCV (reused from the Emgu LiteRT
demo's own list, same pinned Emgu.CV.runtime.maui.mini version), and the models, fonts and sample images the demo
uses. Licence texts that aren't on this machine are downloaded from the projects' repositories and cached in
tools/.license_cache (not committed).

Run it from the demo folder after changing packages, models or assets, with the demo restored:

    python3 tools/make_licenses.py

Requires network access the first time (for the cached texts) and `dotnet` on the PATH.
"""

import gzip
import hashlib
import json
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
DEMO = os.path.dirname(HERE)
REPO = os.path.dirname(os.path.dirname(DEMO))
CACHE = os.path.join(HERE, ".license_cache")
NUGET = os.path.expanduser("~/.nuget/packages")
OUTPUT = os.path.join(DEMO, "Resources", "Raw", "licenses.json.gz")
# The .NET version the generated props target: the installed dotnet's.
NET = "net" + subprocess.run(["dotnet", "--version"], capture_output=True, text=True).stdout.strip().split(".")[0] + ".0"
FRAMEWORKS = [NET + "-android", NET + "-maccatalyst"]

texts = {}
entries = []


def text_key(text):
    text = text.replace("\r\n", "\n").strip() + "\n"
    key = hashlib.sha256(text.encode("utf-8")).hexdigest()[:16]
    texts[key] = text
    return key


def fetch(url):
    """A licence text from the web, cached."""
    os.makedirs(CACHE, exist_ok=True)
    path = os.path.join(CACHE, hashlib.sha256(url.encode()).hexdigest()[:24] + ".txt")
    if not os.path.exists(path):
        # curl: more reliable here than Python's own HTTPS client against some hosts.
        result = subprocess.run(["curl", "-sSfL", "--retry", "3", "-m", "60", "-A", "Emgu TF licence generator", url],
                                 capture_output=True)
        if result.returncode != 0:
            sys.exit(f"Couldn't download {url}: {result.stderr.decode(errors='replace').strip()}")
        data = result.stdout.decode("utf-8", "replace")
        with open(path, "w", encoding="utf-8") as f:
            f.write(data)
    with open(path, encoding="utf-8") as f:
        return f.read()


def read(path):
    with open(path, encoding="utf-8", errors="replace") as f:
        return f.read()


def add(category, name, license, text, version=None, copyright=None, url=None, used_for=None, packages=None, notice=None):
    entry = {"category": category, "name": name, "license": license}
    if version:
        entry["version"] = version
    if copyright:
        entry["copyright"] = copyright
    if url:
        entry["url"] = url
    if used_for:
        entry["usedFor"] = used_for
    if packages:
        entry["packages"] = sorted(packages, key=str.lower)
    if notice:
        entry["notice"] = notice
    entry["text"] = text_key(text)
    entries.append(entry)


APACHE = None  # The Apache License 2.0's text, read from the vendored TensorFlow submodule's LICENSE below.

MIT_TEMPLATE = """MIT License

Copyright (c) {copyright}

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
"""

BSD3_TEMPLATE = """Copyright (c) {copyright}

Redistribution and use in source and binary forms, with or without modification, are permitted provided that the
following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this list of conditions and the following
   disclaimer.
2. Redistributions in binary form must reproduce the above copyright notice, this list of conditions and the following
   disclaimer in the documentation and/or other materials provided with the distribution.
3. Neither the name of the copyright holder nor the names of its contributors may be used to endorse or promote
   products derived from this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES,
INCLUDING, BUT NOT LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY,
WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
"""


# ---------------------------------------------------------------- This app

def this_app():
    add("This app", "Emgu TF", "GPL-3.0 or Emgu commercial licence", read(os.path.join(REPO, "LICENSE.txt")),
        copyright="Copyright (C) 2004-2026 EMGU Corporation", url="https://www.emgu.com",
        used_for="This demo and its Emgu.TF, Emgu.TF.Models and Emgu.TF.Runtime libraries")


# ---------------------------------------------------------------- Models, fonts, sample media

def curated():
    model = "Models (downloaded when first used)"
    emgucv_models = "https://github.com/emgucv/models/"
    add(model, "Inception (tensorflow_inception_graph.pb)", "Apache-2.0", APACHE, copyright="The TensorFlow Authors",
        url=emgucv_models + "tree/master/inception",
        used_for="Object recognition demo; trained on ImageNet; re-hosted by Emgu from TensorFlow's original "
        "tensorflow_inception_graph.pb / imagenet_comp_graph_label_strings.txt")
    add(model, "Inception flower retrain (optimized_graph.pb)", "Apache-2.0", APACHE, copyright="The TensorFlow Authors",
        url=emgucv_models + "tree/master/inception_flower_retrain",
        used_for="Flower recognition demo; the Inception model above retrained on TensorFlow's flower_photos "
        "dataset with the retrain.py tutorial script; re-hosted by Emgu")
    add(model, "Mobile Multibox detector (multibox_model.pb)", "Apache-2.0", APACHE, copyright="The TensorFlow Authors",
        url=emgucv_models + "tree/master/mobile_multibox_v1a",
        used_for="People detection demo; TensorFlow's mobile multibox detector example; re-hosted by Emgu")
    add(model, "Stylize (stylize_quantized.pb)", "Apache-2.0", APACHE, copyright="Google LLC (Magenta / TensorFlow Authors)",
        url=emgucv_models + "tree/master/stylize_v1",
        used_for="Stylize demo; a multi-style neural style transfer model (\"A Learned Representation for Artistic "
        "Style\"), quantized; re-hosted by Emgu")
    add(model, "Resnet 50 classification (resnet_50_classification_1.zip)", "Apache-2.0", APACHE, copyright="The TensorFlow Authors",
        url=emgucv_models + "tree/master/resnet",
        used_for="Resnet object recognition demo; a Resnet-50 SavedModel trained on ImageNet "
        "(TensorFlow's ImageNetLabels.txt), with the labels; re-hosted by Emgu")

    fonts = "Fonts"
    add(fonts, "Inter", "OFL-1.1", fetch("https://raw.githubusercontent.com/rsms/inter/v4.1/LICENSE.txt"),
        version="4.001", copyright="Copyright 2016 The Inter Project Authors", url="https://rsms.me/inter/")
    add(fonts, "Open Sans", "Apache-2.0", APACHE, version="1.10",
        copyright="Digitized data copyright © 2010-2011, Google Corporation", url="https://fonts.google.com/specimen/Open+Sans")
    add(fonts, "Material Symbols", "Apache-2.0", APACHE, copyright="Copyright 2026 Google LLC",
        url="https://github.com/google/material-design-icons")

    media = "Sample media"
    # Matched by content (Git blob hash) with OpenCV's repositories.
    add(media, "Sample photo: space shuttle (space_shuttle.jpg)", "Apache-2.0", APACHE, copyright="OpenCV team",
        url="https://github.com/opencv/opencv/blob/4.x/doc/tutorials/dnn/images/space_shuttle.jpg",
        used_for="Sample image for the Inception and Resnet demos; the same file is in OpenCV's DNN tutorial images")
    # Matched by content with TensorFlow's own multibox_detector example.
    add(media, "Sample photo: surfers (surfers.jpg)", "Apache-2.0", APACHE, copyright="The TensorFlow Authors",
        url="https://github.com/tensorflow/tensorflow/blob/master/tensorflow/examples/multibox_detector/data/surfers.jpg",
        used_for="Sample image for the People detection and Stylize demos")
    add(media, "Sample photo: tulips (tulips.jpg)", "CC BY 2.0",
        "Photo by Dan Kamminga, https://www.flickr.com/photos/dankamminga/11746276/\n\n"
        "Licensed under the Creative Commons Attribution 2.0 License: https://creativecommons.org/licenses/by/2.0/\n\n"
        "From TensorFlow's flower_photos dataset (tulips/11746276_de3dec8201.jpg),\n"
        "https://storage.googleapis.com/download.tensorflow.org/example_images/flower_photos.tgz; unchanged.",
        copyright="Dan Kamminga", url="https://www.flickr.com/photos/dankamminga/11746276/",
        used_for="Sample image for the Flower recognition demo")


# ---------------------------------------------------------------- TensorFlow and its major native dependencies

# A curated (not exhaustive) list of the major third-party native libraries TensorFlow's own build vendors, found
# under tensorflow/third_party in the submodule. TensorFlow's own build graph has dozens of smaller dependencies;
# this lists the significant ones a user would recognize, not a full `bazel query` of the native build (TF's own
# graph is too large for that to be practical here, unlike the handful of libraries a Bazel repo query against a much
# smaller native target would turn up).
def tensorflow_native():
    category = "TensorFlow and native third-party libraries"
    tf_dir = os.path.join(REPO, "tensorflow")
    add(category, "TensorFlow", "Apache-2.0", APACHE, copyright="The TensorFlow Authors",
        url="https://github.com/tensorflow/tensorflow",
        used_for="The native inference engine (tfextern) every demo runs on")

    for name, url, license, copyright in [
        ("Abseil", "https://raw.githubusercontent.com/abseil/abseil-cpp/master/LICENSE", "Apache-2.0", "Google LLC"),
        ("Protocol Buffers", "https://raw.githubusercontent.com/protocolbuffers/protobuf/main/LICENSE", "BSD-3-Clause", "Google LLC"),
        ("Eigen", "https://gitlab.com/libeigen/eigen/-/raw/master/COPYING.MPL2", "MPL-2.0 (some files BSD-3-Clause or Apache-2.0)",
         "The Eigen Authors"),
        ("FlatBuffers", "https://raw.githubusercontent.com/google/flatbuffers/master/LICENSE", "Apache-2.0", "Google Inc."),
        ("ICU", "https://raw.githubusercontent.com/unicode-org/icu/main/LICENSE", "Unicode-DFS-2016", "Unicode, Inc."),
        ("BoringSSL", "https://raw.githubusercontent.com/google/boringssl/master/LICENSE", "OpenSSL and ISC",
         "The BoringSSL Authors (Google Inc. and the OpenSSL / ISC contributors)"),
        ("Ruy", "https://raw.githubusercontent.com/google/ruy/master/LICENSE", "Apache-2.0", "Google LLC"),
        ("libjpeg-turbo", "https://raw.githubusercontent.com/libjpeg-turbo/libjpeg-turbo/main/LICENSE.md",
         "IJG, BSD-3-Clause and zlib", "The Independent JPEG Group; libjpeg-turbo contributors"),
        ("zlib", "https://raw.githubusercontent.com/madler/zlib/master/LICENSE", "zlib", "Jean-loup Gailly and Mark Adler"),
        ("nsync", "https://raw.githubusercontent.com/google/nsync/master/LICENSE", "Apache-2.0", "Google Inc."),
        ("farmhash", "https://raw.githubusercontent.com/google/farmhash/master/COPYING", "MIT", "Google, Inc."),
    ]:
        if url is None:
            print("warning: no licence URL for", name, "- skipped")
            continue
        add(category, name, license, fetch(url), copyright=copyright,
            url=url.replace("raw.githubusercontent.com", "github.com").rsplit("/LICENSE", 1)[0].rsplit("/master", 1)[0].rsplit("/main", 1)[0],
            used_for="Native dependency of TensorFlow (tensorflow/third_party)")


# ---------------------------------------------------------------- Emgu CV and OpenCV

def opencv():
    category = "Emgu CV and OpenCV"
    emgu = os.path.join(NUGET, "emgu.cv", "5.1.0.6721", "LICENSE.txt")
    if not os.path.exists(emgu):
        print("warning: Emgu.CV 5.1.0.6721 not found in the NuGet cache - restore the demo first; skipping Emgu CV/OpenCV entries")
        return
    add(category, "Emgu CV", "GPL-3.0 or Emgu commercial licence", read(emgu), version="5.1.0",
        copyright="Copyright (C) Emgu Corporation", url="https://www.emgu.com", used_for="Image decoding and drawing in the demos")
    cv = "https://raw.githubusercontent.com/opencv/opencv/5.1.0/"
    add(category, "OpenCV", "Apache-2.0", fetch(cv + "LICENSE") + "\n\n" + fetch(cv + "COPYRIGHT"), version="5.1.0",
        url="https://opencv.org")
    for name, version, license, path, url in [
        ("libjpeg-turbo (in OpenCV)", "3.1.2", "IJG, BSD-3-Clause and zlib", "3rdparty/libjpeg-turbo/LICENSE.md", "https://libjpeg-turbo.org"),
        ("libpng", "1.6.57", "libpng-2.0", "3rdparty/libpng/LICENSE", "http://www.libpng.org"),
        ("libtiff", "4.7.2", "libtiff", "3rdparty/libtiff/LICENSE.md", "https://libtiff.gitlab.io/libtiff/"),
        ("libwebp", None, "BSD-3-Clause", "3rdparty/libwebp/COPYING", "https://developers.google.com/speed/webp"),
        ("OpenJPEG", "2.5.4", "BSD-2-Clause", "3rdparty/openjpeg/LICENSE", "https://www.openjpeg.org"),
        ("zlib (in OpenCV)", "1.3.2 (Apple), 1.3.0.1 (Android)", "zlib", "3rdparty/zlib/LICENSE", "https://zlib.net"),
    ]:
        add(category, name, license, fetch(cv + path), version=version, url=url)


# ---------------------------------------------------------------- .NET packages

def nuget_license(package, version):
    folder = os.path.join(NUGET, package.lower(), version.lower())
    spec = next((os.path.join(folder, f) for f in os.listdir(folder) if f.endswith(".nuspec")), None) if os.path.isdir(folder) else None
    if spec is None:
        return None
    s = read(spec)
    m = re.search(r'<license type="(\w+)"[^>]*>([^<]+)</license>', s)
    copyright = (re.search(r"<copyright>([^<]+)</copyright>", s) or [None, ""])[1].strip()
    url = (re.search(r"<projectUrl>([^<]+)</projectUrl>", s) or [None, ""])[1].strip()
    if m and m.group(1) == "file":
        return {"license": "See licence file", "text": read(os.path.join(folder, m.group(2))), "copyright": copyright, "url": url}
    expression = m.group(2) if m else "See project"
    return {"license": expression, "copyright": copyright, "url": url}


def dotnet_packages():
    packages = {}
    for framework in FRAMEWORKS:
        out = subprocess.run(["dotnet", "list", os.path.join(DEMO, "Maui.Demo.csproj"), "package", "--include-transitive",
                               "--framework", framework], capture_output=True, text=True).stdout
        for line in out.splitlines():
            m = re.match(r"\s*>\s+(\S+)\s+(?:\S+\s+)?(\S+)\s*$", line)
            if m:
                packages[m.group(1)] = m.group(2)
    if not packages:
        sys.exit("dotnet list package found no packages: restore the demo first.")

    groups = {}  # Packages under one licence and copyright are listed together.
    for package, version in sorted(packages.items(), key=lambda p: p[0].lower()):
        info = nuget_license(package, version)
        if info is None:
            print("warning: no nuspec for", package, version)
            continue
        if package.startswith("Emgu."):
            continue  # Emgu CV: already added by opencv(); Emgu TF's own packages are this app's own, not a licence entry.
        if package.startswith(("Xamarin.", "GoogleGson")) or info["license"] == "MIT AND Apache-2.0":
            group = "androidx"
        elif info["license"] == "MIT" and "Microsoft" in info["copyright"]:
            group = "microsoft"
        else:
            group = package
        groups.setdefault(group, []).append((package, version, info))

    category = ".NET packages"
    for group, items in groups.items():
        names = [p for p, _, _ in items]
        package, version, info = items[0]
        if group == "microsoft":
            add(category, ".NET MAUI and other Microsoft packages", "MIT",
                MIT_TEMPLATE.format(copyright=".NET Foundation and Contributors / Microsoft Corporation"),
                copyright="© Microsoft Corporation", url="https://github.com/dotnet", packages=names)
        elif group == "androidx":
            add(category, "AndroidX, Google and Kotlin libraries for .NET for Android", "MIT (bindings) and Apache-2.0 (libraries)",
                MIT_TEMPLATE.format(copyright=".NET Foundation and Contributors") + "\n\n" + APACHE,
                copyright="Bindings © Microsoft Corporation; libraries © Google LLC, The Android Open Source Project and JetBrains s.r.o.",
                url="https://github.com/dotnet/android-libraries", packages=names)
        else:
            license = info["license"]
            if "text" in info:
                text = info["text"]
            elif license == "MIT":
                text = MIT_TEMPLATE.format(copyright=info["copyright"] or package)
            elif license == "Apache-2.0":
                text = APACHE
            elif license == "BSD-3-Clause":
                text = BSD3_TEMPLATE.format(copyright=info["copyright"] or package)
            else:
                text = "Licence: " + license + "\n" + info["url"]
            add(category, package, license, text, version=version, copyright=info["copyright"], url=info["url"],
                packages=names if len(names) > 1 else None)


def main():
    global APACHE
    tf_license = os.path.join(REPO, "tensorflow", "LICENSE")
    APACHE = read(tf_license)
    if "Apache License" not in APACHE:
        sys.exit("tensorflow/LICENSE isn't the Apache License: check the submodule.")
    this_app()
    curated()
    tensorflow_native()
    opencv()
    dotnet_packages()
    data = json.dumps({"entries": entries, "texts": texts}, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
    os.makedirs(os.path.dirname(OUTPUT), exist_ok=True)
    with gzip.open(OUTPUT, "wb", 9) as f:
        f.write(data)
    print(f"{len(entries)} entries, {len(texts)} licence texts, {len(data) / 1024:.0f} KB -> "
          f"{os.path.getsize(OUTPUT) / 1024:.0f} KB {os.path.relpath(OUTPUT, DEMO)}")


if __name__ == "__main__":
    main()
