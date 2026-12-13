#!/usr/bin/env python3
"""Unit tests for the opt-in network DTO Serializable patch."""
import importlib.util
import unittest
from pathlib import Path

MODULE_PATH = Path(__file__).with_name("add_network_dto_serializable.py")
SPEC = importlib.util.spec_from_file_location("add_network_dto_serializable", MODULE_PATH)
TOOL = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(TOOL)


class SerializablePatchTests(unittest.TestCase):
    def test_all_25_types_receive_only_the_attribute(self):
        self.assertEqual(len(TOOL.DTO_TYPES), 25)
        for name in TOOL.DTO_TYPES:
            with self.subTest(type_name=name):
                source = (
                    "using UnityEngine;\n\nnamespace SocketSave\n{\n"
                    f"\tpublic class {name}\n\t{{\n"
                    "\t\tpublic int value;\n\t}\n}\n"
                )
                updated = TOOL.patch_source(source, name)
                self.assertIn(f"\t[System.Serializable]\n\tpublic class {name}", updated)
                self.assertIn("\t\tpublic int value;", updated)
                self.assertEqual(updated.count("public int value;"), 1)

    def test_existing_attribute_is_rejected(self):
        source = "[System.Serializable]\npublic class Example\n{ public int value; }\n"
        with self.assertRaises(ValueError):
            TOOL.patch_source(source, "Example")

    def test_missing_or_duplicate_declaration_is_rejected(self):
        with self.assertRaises(ValueError):
            TOOL.patch_source("public class Other {}", "Example")
        with self.assertRaises(ValueError):
            TOOL.patch_source("public class Example {}\npublic class Example {}", "Example")


if __name__ == "__main__":
    unittest.main()
