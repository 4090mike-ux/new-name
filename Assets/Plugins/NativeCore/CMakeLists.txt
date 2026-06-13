cmake_minimum_required(VERSION 3.16)

project(StarHillCore LANGUAGES CXX)

add_library(StarHillCore SHARED
    StarHillCore.cpp
    StarHillCore.h
)

target_compile_features(StarHillCore PRIVATE cxx_std_17)
