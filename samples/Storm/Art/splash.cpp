// Water that breaks on a ship, computed with the FLIP method: particles carry the water, and a grid keeps its volume.
//
//   g++ -O3 -march=native -ffast-math -fopenmp -o /tmp/splash Art/splash.cpp
//   /tmp/splash SCENE CELL SECONDS FOLDER
//
// FOLDER must exist. SCENE is side, a wave that hits the side of the ship and the stacks above it, or bow, a bow that falls into a crest.
// CELL is the width of a grid cell in meters. The program writes 30 files for each second: the number of particles with
// air in them, and for each one its place, its speed, how much air is mixed in, the seconds it has flown and its number.
// Art/splash.py picks the ones that the game shows. A scene takes two to four minutes on four processors.
//
// X runs along the ship to the bow, Y up and Z out from the ship's side. Only one half of the bow is computed.
#include <cstdio>
#include <cmath>
#include <vector>
#include <string>
#include <algorithm>
#include <cstring>
#include <random>
#include <omp.h>
using namespace std;
typedef float F;
struct V {
    F x, y, z;
    V operator+(V o) const { return {x + o.x, y + o.y, z + o.z}; }
    V operator-(V o) const { return {x - o.x, y - o.y, z - o.z}; }
    V operator*(F s) const { return {x * s, y * s, z * s}; }
};
static F dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
static F len(V a) { return sqrtf(dot(a, a)); }
struct P {
    V x, v;
    F air, foam;
    unsigned id;
};  // air: seconds in the air, foam: how much air is mixed in
int nx, ny, nz;
F h;
V lo;
bool bow;
F T = 0;
inline int I(int i, int j, int k) { return i + nx * (j + ny * k); }
static F smooth(F a, F b, F x) {
    x = min(max((x - a) / (b - a), F(0)), F(1));
    return x * x * (3 - 2 * x);
}
// The ship. Distance is negative inside.
static F deckY(F t) {  // height of the foredeck over the sea for the bow scene: it falls into the wave and comes up again
    return 10.f - 14.5f * smooth(-.35f, 1.65f, t) + 9.f * smooth(2.0f, 4.6f, t);
}
static F shipV(F t) { return bow ? (deckY(t + .01f) - deckY(t - .01f)) / .02f : 0; }
static F solid(V p) {
    if (!bow) {
        // Hull below the deck at y 0, z 0 is its side. A bulwark of 1.1 m.
        F hull = max(p.y, p.z), rail = max(max(p.y - 1.1f, -p.y - 1), max(p.z, -.45f - p.z));
        // The stacks stand one meter behind the side, over the walk, with a gap between two bays.
        F along = fabsf(p.x - 14.2f * roundf(p.x / 14.2f)) - 6.1f;
        F stack = max(max(p.z + 1, along), max(2.5f - p.y, p.y - 15.5f)), hatch = max(max(p.z + 3.6f, along), p.y - 2.6f);
        return min(min(hull, rail), min(stack, hatch));
    }
    F y = p.y - deckY(T);                   // over the deck
    F rake = y * .42f, s = rake + 2 - p.x;  // meters behind the stem at this height
    F flare = .42f + .58f * smooth(-13, 0, y);
    F half = s <= 0 ? -s * -1 : 13.5f * (1 - expf(-s / 15.f)) * flare;
    F side = s <= 0 ? sqrtf(s * s + p.z * p.z) : (p.z - half) * .80f;
    F top = y - (1.2f + .05f * p.x);  // the bulwark
    F hull = max(side, top);
    // Behind the bulwark the deck is open.
    F in = max(-(side + .7f), -(y));  // outside of the well
    return max(hull, -max(side + .7f, -y));
}
static V normal(V p) {
    F e = h * .5f;
    V n = {solid({p.x + e, p.y, p.z}) - solid({p.x - e, p.y, p.z}), solid({p.x, p.y + e, p.z}) - solid({p.x, p.y - e, p.z}),
           solid({p.x, p.y, p.z + e}) - solid({p.x, p.y, p.z - e})};
    F l = len(n) + 1e-6f;
    return n * (1 / l);
}
static unsigned hashu(unsigned x) {
    x ^= x >> 16;
    x *= 0x7feb352du;
    x ^= x >> 15;
    x *= 0x846ca68bu;
    return x ^ x >> 16;
}
static F rnd(unsigned x) { return (hashu(x) & 0xffffff) / 16777216.f; }
static F surface(F x, F z, F t) {  // the sea of the bow scene: a crest that comes in
    F c = x + 17 * t - 21;
    return -1.2f + 5.4f * expf(-c * c / (c > 0 ? 210.f : 62.f)) + .5f * sinf(x * .5f + z * .35f + 5 * t) + .35f * sinf(z * .8f - x * .3f + 3 * t);
}
static F speedOf(F x, F y, F t) {
    F c = x + 17 * t - 21;
    return -11.5f - 5.5f * expf(-c * c / 200) * smooth(-8, 2, y);
}
int main(int c, char** a) {
    string scene = a[1];
    bow = scene == "bow";
    h = atof(a[2]);
    F seconds = atof(a[3]);
    string out = a[4];
    V hi;
    if (bow) {
        lo = {-30, -9, 0};
        hi = {16, 27, 30};
    } else {
        lo = {-23, -11, -9};
        hi = {23, 27, 21};
    }
    nx = int((hi.x - lo.x) / h);
    ny = int((hi.y - lo.y) / h);
    nz = int((hi.z - lo.z) / h);
    size_t N = size_t(nx) * ny * nz;
    printf("%d %d %d %.1fM cells\n", nx, ny, nz, N / 1e6);
    vector<F> u[3], w[3], o[3];
    for (int d = 0; d < 3; d++) {
        u[d].assign(N, 0);
        w[d].assign(N, 0);
        o[d].assign(N, 0);
    }
    vector<char> type(N);
    vector<F> sd(N);
    vector<int> id(N);
    vector<P> ps;
    mt19937 g(5);
    uniform_real_distribution<F> U(0, 1);
    unsigned next = 1;
    auto fill = [&](auto inside, auto speed, F x0, F x1) {
        for (int k = 0; k < nz; k++)
            for (int j = 0; j < ny; j++)
                for (int i = max(0, int((x0 - lo.x) / h)); i < min(nx, int((x1 - lo.x) / h)); i++)
                    for (int s = 0; s < 8; s++) {
                        V p = {lo.x + (i + ((s & 1) + U(g)) * .5f) * h, lo.y + (j + ((s >> 1 & 1) + U(g)) * .5f) * h,
                               lo.z + (k + ((s >> 2) + U(g)) * .5f) * h};
                        if (inside(p) && solid(p) > .02f) ps.push_back({p, speed(p), 0, 0, next++});
                    }
    };
    const F Run = -11.5f;
    auto crest = [](F x) { return 1.0f - 8.8f + 9.8f * expf(-powf(x / 12.5f, 2)) * (1 + .10f * sinf(x * 1.1f + 1)) + .5f * sinf(x * 2.1f); };
    if (bow) fill([&](V p) { return p.y < surface(p.x, p.z, 0); }, [&](V p) { return V{speedOf(p.x, p.y, 0), 0, 0}; }, lo.x, hi.x);
    else
        fill(
            [&](V p) {
                if (p.z < .1f) return false;
                if (p.y < -7.8f) return true;
                F top = crest(p.x), face = 3.0f + 1.6f * sinf(p.x * .30f + .6f) + .7f * sinf(p.x * .95f);
                F lean = (p.y + 7.8f) * .16f;  // the crest hangs over
                return p.z > face - lean + 1.2f && p.y < top - .55f * max(F(0), p.z - face - 4.5f);
            },
            [&](V p) {
                F k = smooth(-10, -5, p.y);
                return V{0, (1 + 5.5f * k), -(3 + 13.f * k)};
            },
            lo.x, hi.x);
    printf("%.2fM particles\n", ps.size() / 1e6);
    int frame = 0;
    F since = 0;
    const F g0 = -9.81f;
    double t0 = omp_get_wtime();
    vector<int> start, cells, cnt(N + 1);
    vector<P> tmp;
    vector<F> p_, r_, z_, q_, b_, press(N, 0);
    auto at = [&](const vector<F>& f, F x, F y, F z) {  // trilinear in index space
        x = min(max(x, F(0)), nx - 1.001f);
        y = min(max(y, F(0)), ny - 1.001f);
        z = min(max(z, F(0)), nz - 1.001f);
        int i = int(x), j = int(y), k = int(z);
        F fx = x - i, fy = y - j, fz = z - k;
        const F* q = &f[I(i, j, k)];
        int Y = nx, Z = nx * ny;
        return (1 - fz) * ((1 - fy) * ((1 - fx) * q[0] + fx * q[1]) + fy * ((1 - fx) * q[Y] + fx * q[Y + 1])) +
               fz * ((1 - fy) * ((1 - fx) * q[Z] + fx * q[Z + 1]) + fy * ((1 - fx) * q[Z + Y] + fx * q[Z + Y + 1]));
    };
    auto face = [&](int d, const vector<F>* f, V p) {
        F x = (p.x - lo.x) / h - .5f, y = (p.y - lo.y) / h - .5f, z = (p.z - lo.z) / h - .5f;
        if (d == 0) x += .5f;
        if (d == 1) y += .5f;
        if (d == 2) z += .5f;
        return at(f[d], x, y, z);
    };
    while (T < seconds) {
        F fast = 1;
#pragma omp parallel for reduction(max : fast)
        for (size_t i = 0; i < ps.size(); i++)
            if (ps[i].air < .1f) fast = max(fast, len(ps[i].v));
        F dt = min(1 / 60.f, 3.2f * h / fast);
        dt = min(dt, 1 / 30.f - since + 1e-5f);
        // Water that comes in with the wave.
        if (bow) {
            vector<char> has(size_t(ny) * nz, 0);
            F x1 = hi.x - 2 * h;
            size_t before = ps.size();
            static vector<char> full;
            full.assign(size_t(3) * ny * nz, 0);
            for (auto& p : ps) {
                int i = int((p.x.x - lo.x) / h) - (nx - 3);
                if (i >= 0 && i < 3) {
                    int j = int((p.x.y - lo.y) / h), k = int((p.x.z - lo.z) / h);
                    if (j >= 0 && j < ny && k >= 0 && k < nz) full[i + 3 * (j + ny * k)]++;
                }
            }
            for (int k = 0; k < nz; k++)
                for (int j = 0; j < ny; j++)
                    for (int i = 0; i < 3; i++)
                        for (int s = full[i + 3 * (j + ny * k)]; s < 7; s++) {
                            V p = {lo.x + (nx - 3 + i + U(g)) * h, lo.y + (j + U(g)) * h, lo.z + (k + U(g)) * h};
                            if (p.y < surface(p.x, p.z, T)) ps.push_back({p, {speedOf(p.x, p.y, T), 0, 0}, 0, 0, next++});
                        }
        }
        // Sort by cell.
        fill_n(cnt.begin(), N + 1, 0);
        size_t M = ps.size();
        vector<int> cell(M);
#pragma omp parallel for
        for (size_t i = 0; i < M; i++) {
            V p = ps[i].x;
            int x = min(max(int((p.x - lo.x) / h), 0), nx - 1), y = min(max(int((p.y - lo.y) / h), 0), ny - 1),
                z = min(max(int((p.z - lo.z) / h), 0), nz - 1);
            cell[i] = I(x, y, z);
        }
        for (size_t i = 0; i < M; i++) cnt[cell[i] + 1]++;
        for (size_t i = 0; i < N; i++) cnt[i + 1] += cnt[i];
        tmp.resize(M);
        {
            vector<int> c2(cnt.begin(), cnt.end() - 1);
            for (size_t i = 0; i < M; i++) tmp[c2[cell[i]]++] = ps[i];
        }
        ps.swap(tmp);
        F shipv = shipV(T);
#pragma omp parallel for
        for (int k = 0; k < nz; k++)
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++) {
                    int q = I(i, j, k);
                    sd[q] = solid({lo.x + (i + .5f) * h, lo.y + (j + .5f) * h, lo.z + (k + .5f) * h});
                    type[q] = sd[q] < 0 ? 2 : cnt[q + 1] > cnt[q] ? 1 : 0;
                }
        // Particles to faces, two colors of slabs so that no two threads write to the same place.
        for (int d = 0; d < 3; d++) {
            fill_n(u[d].begin(), N, 0.f);
            fill_n(w[d].begin(), N, 0.f);
        }
        for (int color = 0; color < 3; color++)
#pragma omp parallel for schedule(dynamic)
            for (int k = color; k < nz; k += 3)
                for (int q = cnt[I(0, 0, k)]; q < cnt[I(0, 0, k) + nx * ny]; q++) {
                    const P& p = ps[q];
                    F vel[3] = {p.v.x, p.v.y, p.v.z};
                    for (int d = 0; d < 3; d++) {
                        F x = (p.x.x - lo.x) / h - (d == 0 ? 0 : .5f), y = (p.x.y - lo.y) / h - (d == 1 ? 0 : .5f),
                          z = (p.x.z - lo.z) / h - (d == 2 ? 0 : .5f);
                        x = min(max(x, F(0)), nx - 1.001f);
                        y = min(max(y, F(0)), ny - 1.001f);
                        z = min(max(z, F(0)), nz - 1.001f);
                        int i = int(x), j = int(y), l = int(z);
                        F fx = x - i, fy = y - j, fz = z - l;
                        for (int e = 0; e < 8; e++) {
                            F W = (e & 1 ? fx : 1 - fx) * (e & 2 ? fy : 1 - fy) * (e & 4 ? fz : 1 - fz);
                            int at = I(i + (e & 1), j + (e >> 1 & 1), l + (e >> 2));
                            u[d][at] += W * vel[d];
                            w[d][at] += W;
                        }
                    }
                }
#pragma omp parallel for
        for (size_t i = 0; i < N; i++)
            for (int d = 0; d < 3; d++)
                if (w[d][i] > 1e-6f) u[d][i] /= w[d][i];
        for (int d = 0; d < 3; d++) o[d] = u[d];
#pragma omp parallel for
        for (size_t i = 0; i < N; i++) u[1][i] += g0 * dt;
        // Walls: the ship and the ends of the basin.
        F inflow = bow ? Run : 0;
        const int S[3] = {1, nx, nx * ny};
#pragma omp parallel for
        for (int k = 0; k < nz; k++)
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++) {
                    int q = I(i, j, k);
                    int c3[3] = {i, j, k};
                    for (int d = 0; d < 3; d++) {
                        if (c3[d] == 0) {
                            if (d == 0 && !bow) continue;
                            u[d][q] = d == 0 ? inflow : 0;
                            w[d][q] = 1;
                            continue;
                        }
                        if (type[q] == 2 || type[q - S[d]] == 2) {
                            u[d][q] = d == 1 ? shipv : 0;
                            w[d][q] = max(w[d][q], 1e-3f);
                        }
                        if (d == 0 && bow && i == nx - 1) {
                            u[0][q] = speedOf(hi.x, lo.y + (j + .5f) * h, T);
                            w[0][q] = 1;
                        }
                    }
                }
        // Pressure over the cells with water.
        cells.clear();
        for (size_t i = 0; i < N; i++) {
            id[i] = -1;
            if (type[i] == 1) {
                id[i] = cells.size();
                cells.push_back(i);
            }
        }
        int C = cells.size();
        vector<int> nb(size_t(C) * 6);
        vector<F> dg(C);
        b_.assign(C, 0);
        p_.assign(C, 0);
#pragma omp parallel for
        for (int m = 0; m < C; m++) {
            int q = cells[m], i = q % nx, j = q / nx % ny, k = q / (nx * ny);
            int c3[3] = {i, j, k}, n3[3] = {nx, ny, nz};
            F div = 0, n = 0;
            for (int d = 0; d < 3; d++) {
                bool first = c3[d] == 0, last = c3[d] == n3[d] - 1;
                bool open = !bow && d == 0;
                F e = last ? (d == 0 ? (bow ? u[0][q] : u[0][q]) : (d == 1 ? u[1][q] : 0)) : u[d][q + S[d]];
                div += e - u[d][q];
                nb[m * 6 + d * 2] = nb[m * 6 + d * 2 + 1] = -1;
                if (!first && type[q - S[d]] != 2) {
                    n++;
                    nb[m * 6 + d * 2] = id[q - S[d]];
                }
                if (!last && type[q + S[d]] != 2) {
                    n++;
                    nb[m * 6 + d * 2 + 1] = id[q + S[d]];
                }
                if (last && d == 1) n++;
                if (open && (first || last)) n++;
            }
            // Crowded cells push apart, so that the water keeps its volume.
            int many = cnt[q + 1] - cnt[q];
            F crowd = many > 9 ? min(.5f * (many / 8.f - 1), F(1)) * h / dt * .10f : 0;
            b_[m] = -(div - crowd);
            dg[m] = max(n, F(1));
            p_[m] = press[q];
        }
        auto mul = [&](const vector<F>& x, vector<F>& y) {
#pragma omp parallel for
            for (int m = 0; m < C; m++) {
                F s = dg[m] * x[m];
                const int* n = &nb[size_t(m) * 6];
                for (int e = 0; e < 6; e++)
                    if (n[e] >= 0) s -= x[n[e]];
                y[m] = s;
            }
        };
        r_.assign(C, 0);
        z_.assign(C, 0);
        q_.assign(C, 0);
        mul(p_, q_);
        double rz = 0, bb = 0;
#pragma omp parallel for reduction(+ : rz, bb)
        for (int m = 0; m < C; m++) {
            r_[m] = b_[m] - q_[m];
            z_[m] = r_[m] / dg[m];
            rz += double(r_[m]) * z_[m];
            bb += double(b_[m]) * b_[m];
        }
        vector<F> s_(z_);
        int it = 0;
        for (; it < 220; it++) {
            mul(s_, q_);
            double sq = 0;
#pragma omp parallel for reduction(+ : sq)
            for (int m = 0; m < C; m++) sq += double(s_[m]) * q_[m];
            if (sq <= 0) break;
            F al = rz / sq;
            double rn = 0, rr = 0;
#pragma omp parallel for reduction(+ : rn, rr)
            for (int m = 0; m < C; m++) {
                p_[m] += al * s_[m];
                r_[m] -= al * q_[m];
                z_[m] = r_[m] / dg[m];
                rn += double(r_[m]) * z_[m];
                rr += double(r_[m]) * r_[m];
            }
            if (rr < 4e-5 * bb) break;
            F be = rn / rz;
            rz = rn;
#pragma omp parallel for
            for (int m = 0; m < C; m++) s_[m] = z_[m] + be * s_[m];
        }
        fill_n(press.begin(), N, 0.f);
        for (int m = 0; m < C; m++) press[cells[m]] = p_[m];
#pragma omp parallel for
        for (int k = 0; k < nz; k++)
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++) {
                    int q = I(i, j, k);
                    int c3[3] = {i, j, k};
                    for (int d = 0; d < 3; d++)
                        if (c3[d] > 0) {
                            int e = q - S[d];
                            if (type[q] == 2 || type[e] == 2 || (type[q] != 1 && type[e] != 1)) continue;
                            u[d][q] -= press[q] - press[e];
                        }
                }
        // Carry the speeds a little way into the air.
        for (int d = 0; d < 3; d++)
            for (int pass = 0; pass < 2; pass++) {
                vector<pair<int, F>> add;
#pragma omp parallel
                {
                    vector<pair<int, F>> mine;
#pragma omp for nowait
                    for (int k = 1; k < nz - 1; k++)
                        for (int j = 1; j < ny - 1; j++)
                            for (int i = 1; i < nx - 1; i++) {
                                int q = I(i, j, k);
                                if (w[d][q] > 1e-6f) continue;
                                F s = 0;
                                int n = 0;
                                for (int e = 0; e < 3; e++)
                                    for (int f : {q - S[e], q + S[e]})
                                        if (w[d][f] > 1e-6f) {
                                            s += u[d][f];
                                            n++;
                                        }
                                if (n) mine.push_back({q, s / n});
                            }
#pragma omp critical
                    add.insert(add.end(), mine.begin(), mine.end());
                }
                for (auto& e : add) {
                    u[d][e.first] = e.second;
                    o[d][e.first] = e.second;
                    w[d][e.first] = 1;
                }
            }
        // Faces back to particles, and move them. Lone drops fly on their own, slowed by the wind.
        const V wind = {-9, 0, bow ? 2.f : -4.f};
#pragma omp parallel for schedule(static, 4096)
        for (size_t m = 0; m < M; m++) {
            P& p = ps[m];
            int i = min(max(int((p.x.x - lo.x) / h), 0), nx - 1), j = min(max(int((p.x.y - lo.y) / h), 0), ny - 1),
                k = min(max(int((p.x.z - lo.z) / h), 0), nz - 1);
            int full = 0, near = 0;
            for (int kk = max(k - 1, 0); kk <= min(k + 1, nz - 1); kk++)
                for (int jj = max(j - 1, 0); jj <= min(j + 1, ny - 1); jj++)
                    for (int ii = max(i - 1, 0); ii <= min(i + 1, nx - 1); ii++) {
                        int q = I(ii, jj, kk), n = cnt[q + 1] - cnt[q];
                        near += n;
                        full += n >= 4;
                    }
            bool lone = full <= 7;
            if (!lone) {
                V pic = {face(0, u, p.x), face(1, u, p.x), face(2, u, p.x)}, old = {face(0, o, p.x), face(1, o, p.x), face(2, o, p.x)};
                V keep = p.v + (pic - old);
                p.v = keep * .97f + pic * .03f;
                p.air = max(p.air - dt * 3, F(0));
            } else {
                p.v.y += g0 * dt;
                p.air += dt;
            }
            // Small drops drift and heavy ones fall.
            F size = rnd(p.id * 7 + 1), drag = lone ? .06f + 1.5f * size * size * size * min(p.air * 1.5f, F(1)) : near < 110 ? .05f : 0;
            p.v = p.v + (wind * (1 + max(F(0), p.x.y) / 30) - p.v) * min(drag * dt, F(.5));
            // Air gets into water that breaks: fast against its surroundings, or thin.
            F gain = lone ? 4 : full < 20 ? 1.6f : 0;
            F sx = solid(p.x);
            if (sx < 1.2f && len(p.v) > 5) gain += 2;
            p.foam = min(p.foam + gain * dt, F(1)) * (gain == 0 ? 1 - .30f * dt : 1);
            V mid = p.x + p.v * (dt * .5f);
            V vm = p.v;
            if (!lone) vm = (V{face(0, u, mid), face(1, u, mid), face(2, u, mid)}) * .5f + p.v * .5f;
            p.x = p.x + vm * dt;
            F s = solid(p.x);
            if (s < .03f) {
                V n = normal(p.x);
                p.x = p.x + n * (.03f - s);
                V rel = {p.v.x, p.v.y - shipv, p.v.z};
                F vn = dot(rel, n);
                if (vn < 0) p.v = p.v - n * vn;
            }
            if (bow && p.x.z < 0) {
                p.x.z = -p.x.z;
                p.v.z = fabsf(p.v.z);
            }
            if (p.x.y < lo.y + .02f) {
                p.x.y = lo.y + .02f;
                p.v.y = max(p.v.y, F(0));
            }
            if (!bow && p.x.z > hi.z - .02f) {
                p.x.z = hi.z - .02f;
                p.v.z = min(p.v.z, F(0));
            }
        }
        T += dt;
        since += dt;
        ps.erase(remove_if(ps.begin(), ps.end(),
                           [&](const P& p) {
                               return p.x.x < lo.x - 25 || p.x.x > hi.x + .5f || !(p.x.y < 80) || (p.x.x < lo.x && p.air < .05f) ||
                                      p.x.z > hi.z + 20 || p.x.z < lo.z - 30 || (p.x.z > hi.z && p.air < .05f) || p.x.y < lo.y;
                           }),
                 ps.end());
        if (since > 1 / 30.f - 1e-4f) {
            since = 0;
            char name[300];
            snprintf(name, 300, "%s/%03d.bin", out.c_str(), frame++);
            FILE* f = fopen(name, "wb");
            // Only water with air in it is white. The sea itself is drawn by the game.
            vector<float> buf;
            for (auto& p : ps)
                if (p.foam > .04f || p.air > .02f) {
                    float e[9] = {p.x.x, p.x.y, p.x.z, p.v.x, p.v.y, p.v.z, p.foam, p.air, 0};
                    memcpy(e + 8, &p.id, 4);
                    buf.insert(buf.end(), e, e + 9);
                }
            int n = buf.size() / 9;
            fwrite(&n, 4, 1, f);
            fwrite(buf.data(), 4, buf.size(), f);
            fclose(f);
            if (frame % 10 == 1) {
                F top = -99, sp = 0;
                for (auto& p : ps) {
                    top = max(top, p.x.y);
                    sp = max(sp, len(p.v));
                }
                printf("frame %d t %.2f  %.2fM particles %d white, %d it, top %.1f, %.0f m/s, %.0f s\n", frame, T, ps.size() / 1e6, n, it, top, sp,
                       omp_get_wtime() - t0);
                fflush(stdout);
            }
        }
    }
}
