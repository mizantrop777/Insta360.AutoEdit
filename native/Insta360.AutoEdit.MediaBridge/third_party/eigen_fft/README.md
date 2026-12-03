Eigen 3.4.0 ei_kissfft_impl.h, unmodified.
Source: https://gitlab.com/libeigen/eigen/-/raw/3.4.0/unsupported/Eigen/src/FFT/ei_kissfft_impl.h
MPL-2.0, Mark Borgerding copyright retained in the source.
The mobile library uses Eigen::internal::kissfft_impl<float>; Windows uses the same public implementation. Algorithm equivalence is checked separately; this is not a claim of Android libm/compiler identity.
The wrapper supplies only standard sin/cos and Eigen's PI/unused macros; no Eigen matrix dependency is required.
