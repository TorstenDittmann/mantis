"""Match a release tag to the Mantis tool version in the checked-out revision."""
import argparse
from pathlib import Path
import re
from xml.etree import ElementTree

PROJECT = Path(__file__).resolve().parents[1] / 'src/Mantis.Cli/Mantis.Cli.csproj'
NUMBER = r'(?:0|[1-9][0-9]*)'
VERSION = re.compile(rf'{NUMBER}\.{NUMBER}\.{NUMBER}(?:-(?:beta|rc)\.{NUMBER})?')


def release_tag(project, proposed=None):
    versions = ElementTree.parse(project).findall('./PropertyGroup/Version')
    if len(versions) != 1 or not VERSION.fullmatch(versions[0].text or ''):
        raise ValueError('Expected one SDK version of the form X.Y.Z, X.Y.Z-beta.N or X.Y.Z-rc.N.')
    expected = 'v' + versions[0].text
    if proposed is not None and proposed != expected:
        raise ValueError(f'Tag must match the SDK version exactly. Expected {expected}.')
    return expected


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('tag', nargs='?', help='Check this tag, or omit to print the expected tag')
    args = parser.parse_args()
    try:
        print(release_tag(PROJECT, args.tag))
    except ValueError as error:
        parser.error(str(error))
