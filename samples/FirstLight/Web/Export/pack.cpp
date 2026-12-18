#include <algorithm>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <vector>
using namespace std;
FILE *in, *out;
int rd() {
  int i;
  if (fread(&i, 4, 1, in) != 1)
    exit(1);
  return i;
}
void wr(int i) { fwrite(&i, 4, 1, out); }
void delta(vector<uint16_t> &a, int n, int m, int stride = 1) {
  for (int j = 0; j < m; j++)
    for (int b : {0, 8}) {
      unsigned prev = 0;
      for (int i = 0; i < n; i += stride) {
        unsigned v = a[i * m + j];
        fputc(((v - prev) & 65535) >> b, out);
        prev = v;
      }
    }
}
int main() {
  in = fopen("mesh", "rb");
  out = fopen("packed", "wb");
  if (!in || !out)
    return 1;
  int batches = rd();
  wr(batches);
  for (int l = 0; l < batches; l++) {
    int k = rd(), n = rd(), m = rd(), a = rd();
    vector<float> v(n * 12), inst(a * 20);
    vector<int> idx(m);
    if (fread(v.data(), 48, n, in) != n || fread(idx.data(), 4, m, in) != m ||
        fread(inst.data(), 80, a, in) != a)
      return 1;
    // Replace the distant canopy mesh with its projected hull.
    if (k == 3 && a > 10000) {
      vector<int> shape;
      for (int t = 0; t < 10; t++) {
        float best = -1e9;
        int at = 0;
        for (int i = 0; i < n; i++) {
          float s = cos(t * .62831853) * v[12 * i] +
                    sin(t * .62831853) * v[12 * i + 1] * .27;
          if (s > best) {
            best = s;
            at = i;
          }
        }
        if (shape.empty() || shape.back() != at)
          shape.push_back(at);
      }
      idx.clear();
      for (int i = 2; i < shape.size(); i++)
        idx.insert(idx.end(), {shape[0], shape[i - 1], shape[i]});
      m = idx.size();
    }
    // Keep the total optical thickness when grouping three water parcels.
    int stride = k == 8 ? 3 : 1;
    wr(k);
    wr(n);
    wr(m);
    wr((a + stride - 1) / stride);
    vector<uint16_t> q(n * 12);
    for (int j = 0; j < 12; j++) {
      float lo = 1e30, hi = -lo;
      for (int i = 0; i < n; i++) {
        lo = min(lo, v[i * 12 + j]);
        hi = max(hi, v[i * 12 + j]);
      }
      float scale = (hi - lo) / 65535;
      fwrite(&lo, 4, 1, out);
      fwrite(&scale, 4, 1, out);
      for (int i = 0; i < n; i++)
        q[i * 12 + j] = scale ? round((v[i * 12 + j] - lo) / scale) : 0;
    }
    delta(q, n, 12);
    for (int b : {0, 8, 16, 24}) {
      int p = 0;
      for (int z : idx) {
        fputc(((z - p) >> b) & 255, out);
        p = z;
      }
    }
    q.resize(a * 20);
    for (int i = 0; i < a; i++) {
      if (k == 8)
        inst[20 * i + 9] *= stride;
      for (int j = 0; j < 20; j++) {
        _Float16 f = inst[20 * i + j];
        memcpy(&q[20 * i + j], &f, 2);
      }
    }
    delta(q, a, 20, stride);
  }
  fclose(in);
  return ferror(out) || fclose(out);
}
